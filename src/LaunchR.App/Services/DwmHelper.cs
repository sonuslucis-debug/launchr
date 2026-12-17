using System.Runtime.InteropServices;

namespace LaunchR.Services;

/// <summary>Windows 11 DWM window attributes (dark mode, rounded corners).</summary>
public static class DwmHelper
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    public static void Apply(IntPtr hwnd, bool dark, bool roundCorners)
    {
        if (hwnd == IntPtr.Zero)
            return;
        try
        {
            var darkValue = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkValue, sizeof(int));

            var corner = roundCorners ? 2 : 1; // 2 = round, 1 = do not round
            DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
        }
        catch
        {
            // Older builds may not know these attributes; ignore.
        }
    }

    public static void SetBorderColor(IntPtr hwnd, System.Windows.Media.Color color)
    {
        if (hwnd == IntPtr.Zero)
            return;
        try
        {
            // COLORREF is 0x00BBGGRR.
            var value = color.R | (color.G << 8) | (color.B << 16);
            DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref value, sizeof(int));
        }
        catch
        {
            // Ignore on unsupported builds.
        }
    }
}
