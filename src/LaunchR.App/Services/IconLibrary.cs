using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace LaunchR.Services;

/// <summary>Reads icons embedded in DLL/EXE/CPL/OCX/ICL/SCR files (for example System32\\shell32.dll).</summary>
public static class IconLibrary
{
    /// <summary>Upper limit of icons offered in the picker for libraries with very many resources.</summary>
    public const int MaxPickerIcons = 400;

    private static readonly string[] LibraryExtensions = { ".dll", ".exe", ".cpl", ".ocx", ".icl", ".scr" };

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, uint nIcons);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint PrivateExtractIcons(
        string szFileName, int nIconIndex, int cxIcon, int cyIcon, IntPtr[] phicon, uint[]? piconid, uint nIcons, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static bool IsLibraryFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;
        return LibraryExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Number of icon resources in the file, or 0 when none can be read.</summary>
    public static int CountIcons(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return 0;
        try
        {
            var count = ExtractIconEx(path, -1, null, null, 0);
            return count == 0 || count > int.MaxValue ? 0 : (int)count;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Extracts icon <paramref name="index"/> at roughly <paramref name="sizePx"/> pixels square.</summary>
    public static BitmapSource? Extract(string path, int index, int sizePx)
    {
        if (string.IsNullOrWhiteSpace(path) || index < 0 || !File.Exists(path))
            return null;

        var handle = ExtractHandle(path, index, sizePx);
        if (handle == IntPtr.Zero && sizePx > 32)
            handle = ExtractHandle(path, index, 32);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch
        {
            return null;
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    public static byte[] EncodePng(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static IntPtr ExtractHandle(string path, int index, int sizePx)
    {
        // PrivateExtractIcons lets us choose the pixel size (used for crisp 256 px storage).
        try
        {
            var icons = new IntPtr[1];
            var extracted = PrivateExtractIcons(path, index, sizePx, sizePx, icons, null, 1, 0);
            if (extracted != 0 && extracted != uint.MaxValue && icons[0] != IntPtr.Zero)
                return icons[0];
        }
        catch
        {
            // Fall back to ExtractIconEx below.
        }

        try
        {
            var large = new IntPtr[1];
            var small = new IntPtr[1];
            var count = ExtractIconEx(path, index, large, small, 1);
            if (count > 0)
            {
                if (sizePx > 16)
                {
                    if (small[0] != IntPtr.Zero)
                        DestroyIcon(small[0]);
                    if (large[0] != IntPtr.Zero)
                        return large[0];
                    return small[0];
                }
                if (large[0] != IntPtr.Zero)
                    DestroyIcon(large[0]);
                return small[0];
            }
        }
        catch
        {
            // No icon available.
        }

        return IntPtr.Zero;
    }
}
