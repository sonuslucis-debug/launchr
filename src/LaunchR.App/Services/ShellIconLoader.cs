using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LaunchR.Core;
using Microsoft.Win32;

namespace LaunchR.Services;

/// <summary>Extracts real Windows shell icons (including shortcut targets) for app tiles.</summary>
public static class ShellIconLoader
{
    private const uint ShgfiIcon = 0x100;
    private const uint ShgfiSmallIcon = 0x1;
    private const uint ShgfiUseFileAttributes = 0x10;
    private const uint ShgfiSysIconIndex = 0x4000;
    private const uint FileAttributeNormal = 0x80;
    private const int ShilLarge = 0;
    private const int ShilExtraLarge = 2;
    private const int IldTransparent = 0x1;

    private static readonly Guid IidImageList = new("46EB5926-582E-4017-9FDF-E8998DAA0950");
    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Gate = new();

    public static ImageSource? GetIcon(string? target, int size = 48)
    {
        if (string.IsNullOrWhiteSpace(target) || TargetInfo.IsUrl(target) || !TargetInfo.TargetExists(target))
            return null;

        var path = TargetInfo.Expand(target);
        lock (Gate)
        {
            if (Cache.TryGetValue(path, out var cached))
                return cached;
        }

        ImageSource? result = null;
        try
        {
            result = ExtractIcon(path, size >= 48);
        }
        catch
        {
            result = null;
        }

        lock (Gate)
            Cache[path] = result;
        return result;
    }

    /// <summary>Icon for web links: the default browser's icon, falling back to the shell .url icon.</summary>
    public static ImageSource? GetUrlIcon(int size = 48)
    {
        const string key = "url::default";
        lock (Gate)
        {
            if (Cache.TryGetValue(key, out var cached))
                return cached;
        }

        ImageSource? result = null;
        try
        {
            var browser = GetDefaultBrowserPath();
            if (!string.IsNullOrWhiteSpace(browser) && File.Exists(browser))
                result = GetIcon(browser, size);

            if (result is null)
            {
                var info = new ShFileInfo();
                var flags = ShgfiIcon | ShgfiUseFileAttributes | (size >= 48 ? 0u : ShgfiSmallIcon);
                if (SHGetFileInfo("LaunchR-link.url", FileAttributeNormal, ref info, (uint)Marshal.SizeOf<ShFileInfo>(), flags) != IntPtr.Zero &&
                    info.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        var source = Imaging.CreateBitmapSourceFromHIcon(
                            info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        source.Freeze();
                        result = source;
                    }
                    finally
                    {
                        DestroyIcon(info.hIcon);
                    }
                }
            }
        }
        catch
        {
            result = null;
        }

        lock (Gate)
            Cache[key] = result;
        return result;
    }

    public static void ClearCache()
    {
        lock (Gate)
            Cache.Clear();
    }

    private static string? GetDefaultBrowserPath()
    {
        try
        {
            using var choice = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice");
            var progId = choice?.GetValue("ProgId") as string;
            if (string.IsNullOrWhiteSpace(progId))
                return null;

            using var commandKey = Registry.ClassesRoot.OpenSubKey($@"{progId}\shell\open\command");
            var command = commandKey?.GetValue(null) as string;
            if (string.IsNullOrWhiteSpace(command))
                return null;

            command = command.Trim();
            if (command.StartsWith('"'))
            {
                var end = command.IndexOf('"', 1);
                if (end > 1)
                    return Environment.ExpandEnvironmentVariables(command.Substring(1, end - 1));
            }

            var match = Regex.Match(command, @"^(.+?\.exe)\b", RegexOptions.IgnoreCase);
            return match.Success ? Environment.ExpandEnvironmentVariables(match.Groups[1].Value.Trim()) : null;
        }
        catch
        {
            return null;
        }
    }

    private static ImageSource? ExtractIcon(string path, bool extraLarge)
    {
        var info = new ShFileInfo();
        var size = (uint)Marshal.SizeOf<ShFileInfo>();

        // First try the 48 px system image list (SHIL_EXTRALARGE).
        if (extraLarge)
        {
            var indexed = SHGetFileInfo(path, 0, ref info, size, ShgfiSysIconIndex);
            if (indexed != IntPtr.Zero)
            {
                var iid = IidImageList;
                if (SHGetImageList(ShilExtraLarge, ref iid, out var list) == 0 && list is not null)
                {
                    var hIcon = IntPtr.Zero;
                    if (list.GetIcon(info.iIcon, IldTransparent, out hIcon) == 0 && hIcon != IntPtr.Zero)
                    {
                        try
                        {
                            var source = Imaging.CreateBitmapSourceFromHIcon(
                                hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                            source.Freeze();
                            return source;
                        }
                        finally
                        {
                            DestroyIcon(hIcon);
                        }
                    }
                }
            }
        }

        // Fallback: classic 32 px large or 16 px small icon.
        info = new ShFileInfo();
        var flags = ShgfiIcon | (extraLarge ? 0u : ShgfiSmallIcon);
        if (SHGetFileInfo(path, 0, ref info, size, flags) != IntPtr.Zero && info.hIcon != IntPtr.Zero)
        {
            try
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(
                    info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally
            {
                DestroyIcon(info.hIcon);
            }
        }

        return null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileInfo
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [ComImport]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
        [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, ref int pi);
        [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
        [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
        [PreserveSig] int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
        [PreserveSig] int Draw(IntPtr pimldp);
        [PreserveSig] int Remove(int i);
        [PreserveSig] int GetIcon(int i, int flags, out IntPtr picon);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref ShFileInfo psfi, uint cbFileInfo, uint uFlags);

    [DllImport("shell32.dll")]
    private static extern int SHGetImageList(int iImageList, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IImageList? ppv);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
