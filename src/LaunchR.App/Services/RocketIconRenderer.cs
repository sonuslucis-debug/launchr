using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LaunchR.Core;

namespace LaunchR.Services;

/// <summary>
/// Draws the LaunchR rocket icon from the supplied vector artwork (style/Launchr_icon.svg) in any
/// chosen fill colour. The navy rounded-square badge and portholes use the artwork's #0E3A5B.
/// Results are cached per colour and pixel size.
/// </summary>
public static class RocketIconRenderer
{
    private const double Canvas = 2000;
    private const double CornerRadius = 158.33;
    private const double PortholeRadius = 75.64;
    private static readonly Color BadgeColor = Color.FromRgb(0x0E, 0x3A, 0x5B);
    private static readonly Point[] Portholes =
    {
        new(1000, 471.79),
        new(1000, 728.21),
        new(1000, 984.62),
    };

    private static readonly Dictionary<(string Hex, int Size), BitmapSource> Cache = new();

    // Paths copied from style/Launchr_icon.svg (viewBox 0 0 2000 2000).
    private static readonly Geometry Body = Freeze(Geometry.Parse(
        "M1271.79,956.6c0,485.28-121.69,878.68-271.79,878.68s-271.79-393.4-271.79-878.68c0-398.69,183.45-735.36,248.92-842.81,11.12-18.25,34.63-18.25,45.75,0,65.47,107.45,248.92,444.12,248.92,842.81Z"));

    private static readonly Geometry FinRight = Freeze(Geometry.Parse(
        "M1351.97,1899.9h-38.68c-82.58,0-95.2-261.65-95.2-314.22v-530.6c0-20.56-.93-67.06,5.46-101.74,4.64-25.18,35.69-34.78,53.99-16.87,32.76,32.05,85.13,87.88,99.89,130.31,60.77,174.7,37.62,770.03,37.62,770.03,0,34.84-28.25,63.09-63.09,63.09Z"));

    private static readonly Geometry FinLeft = Freeze(Geometry.Parse(
        "M648.03,1899.9s29.01-.15,38.68,0c65.74,1.01,95.2-261.65,95.2-314.22v-530.6c0-20.56.93-67.06-5.46-101.74-4.64-25.18-35.69-34.78-53.99-16.87-32.76,32.05-85.13,87.88-99.89,130.31-60.77,174.7-37.62,770.03-37.62,770.03,0,34.84,28.25,63.09,63.09,63.09Z"));

    private static readonly Geometry Nozzle = Freeze(Geometry.Parse(
        "M1100.51,1899.9h-201.01c-12.58,0-22.77-10.2-22.77-22.77l34.02-80.64c0-12.58,10.2-22.77,22.77-22.77h132.96c12.58,0,22.77,10.2,22.77,22.77l34.02,80.64c0,12.58-10.2,22.77-22.77,22.77Z"));

    public static BitmapSource Render(string? colorHex, int size = 64)
    {
        var hex = RocketColors.Resolve(colorHex);
        var pixels = Math.Clamp(size, 8, 256);
        lock (Cache)
        {
            if (Cache.TryGetValue((hex, pixels), out var cached))
                return cached;
        }

        var fillColor = (Color)ColorConverter.ConvertFromString(hex);
        var badgeBrush = new SolidColorBrush(BadgeColor);
        badgeBrush.Freeze();
        var fillBrush = new SolidColorBrush(fillColor);
        fillBrush.Freeze();

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(pixels / Canvas, pixels / Canvas));
            dc.DrawRoundedRectangle(badgeBrush, null, new Rect(0, 0, Canvas, Canvas), CornerRadius, CornerRadius);
            dc.DrawGeometry(fillBrush, null, Body);
            dc.DrawGeometry(fillBrush, null, FinRight);
            dc.DrawGeometry(fillBrush, null, FinLeft);
            dc.DrawGeometry(fillBrush, null, Nozzle);
            foreach (var centre in Portholes)
                dc.DrawEllipse(badgeBrush, null, centre, PortholeRadius, PortholeRadius);
            dc.Pop();
        }

        var bitmap = new RenderTargetBitmap(pixels, pixels, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();

        lock (Cache)
            Cache[(hex, pixels)] = bitmap;
        return bitmap;
    }

    private static Geometry Freeze(Geometry geometry)
    {
        geometry.Freeze();
        return geometry;
    }
}
