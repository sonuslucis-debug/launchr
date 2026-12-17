using System.Runtime.InteropServices;

namespace LaunchR.Services;

public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    public int CenterX => Left + Width / 2;
    public int CenterY => Top + Height / 2;
}

/// <summary>Physical-pixel window placement for popups and overlays, per-monitor DPI aware.</summary>
public static class ScreenGeometry
{
    private const uint MonitorDefaultToNearest = 2;
    private const uint MonitorDefaultToPrimary = 1;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref RECT lprc, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    public static void MoveWindow(IntPtr hwnd, int x, int y, int widthPx, int heightPx)
    {
        if (hwnd == IntPtr.Zero)
            return;
        SetWindowPos(hwnd, IntPtr.Zero, x, y, Math.Max(1, widthPx), Math.Max(1, heightPx),
            SwpNoZOrder | SwpNoActivate | SwpShowWindow);
    }

    /// <summary>Places the popup above the taskbar, horizontally aligned with its taskbar button when known.</summary>
    public static void PlacePopup(IntPtr hwnd, PixelRect? taskbarButton, double widthDip, double heightDip)
    {
        if (hwnd == IntPtr.Zero)
            return;

        IntPtr monitor;
        if (taskbarButton is { } button)
        {
            var anchor = ToRect(button);
            monitor = MonitorFromRect(ref anchor, MonitorDefaultToNearest);
        }
        else
        {
            monitor = MonitorFromPoint(new POINT { X = 0, Y = 0 }, MonitorDefaultToPrimary);
        }

        var info = GetInfo(monitor);
        var scale = GetScale(monitor, hwnd);
        var margin = (int)Math.Round(8 * scale);

        var widthPx = (int)Math.Round(widthDip * scale);
        var heightPx = (int)Math.Round(heightDip * scale);
        widthPx = Math.Min(widthPx, Math.Max(120, info.rcWork.Right - info.rcWork.Left - margin * 2));
        heightPx = Math.Min(heightPx, Math.Max(80, info.rcWork.Bottom - info.rcWork.Top - margin * 2));

        var x = taskbarButton is { } b
            ? b.CenterX - widthPx / 2
            : info.rcWork.Left + (info.rcWork.Right - info.rcWork.Left - widthPx) / 2;

        var minX = info.rcWork.Left + margin;
        var maxX = Math.Max(minX, info.rcWork.Right - widthPx - margin);
        x = Math.Clamp(x, minX, maxX);

        var y = info.rcWork.Bottom - heightPx - margin;
        y = Math.Max(y, info.rcWork.Top + margin);

        MoveWindow(hwnd, x, y, widthPx, heightPx);
    }

    /// <summary>Places an overlay window so its centre sits just above the given physical screen point.</summary>
    public static void PlaceOverlayNear(IntPtr hwnd, int screenX, int screenY, double widthDip, double heightDip)
    {
        if (hwnd == IntPtr.Zero)
            return;

        var monitor = MonitorFromPoint(new POINT { X = screenX, Y = screenY }, MonitorDefaultToNearest);
        var scale = GetScale(monitor, hwnd);
        var widthPx = (int)Math.Round(widthDip * scale);
        var heightPx = (int)Math.Round(heightDip * scale);

        // The overlay's graphic sits at 71% of the window height, so align that point with the click.
        var x = screenX - widthPx / 2;
        var y = screenY - (int)Math.Round(heightPx * 0.71);
        MoveWindow(hwnd, x, y, widthPx, heightPx);
    }

    private static RECT ToRect(PixelRect rect) => new()
    {
        Left = rect.Left, Top = rect.Top, Right = rect.Right, Bottom = rect.Bottom,
    };

    private static MONITORINFO GetInfo(IntPtr monitor)
    {
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
        {
            info.rcMonitor = new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
            info.rcWork = new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1040 };
        }
        return info;
    }

    private static double GetScale(IntPtr monitor, IntPtr hwnd)
    {
        try
        {
            if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, 0, out var dpiX, out _) == 0 && dpiX >= 96)
                return dpiX / 96.0;
        }
        catch
        {
            // Fall through to the window DPI.
        }

        try
        {
            var dpi = GetDpiForWindow(hwnd);
            if (dpi >= 96)
                return dpi / 96.0;
        }
        catch
        {
            // Fall through to 100%.
        }
        return 1.0;
    }
}
