using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LaunchR.Services;

/// <summary>Loads bitmaps at a small decode size and freezes them for safe reuse.</summary>
public static class ImageLoader
{
    public const string DefaultRocketUri = "pack://application:,,,/Assets/launchr_logo.png";

    public static ImageSource DefaultRocket(int decodeWidth = 64)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(DefaultRocketUri, UriKind.Absolute);
        bitmap.DecodePixelWidth = Math.Max(8, decodeWidth);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    public static ImageSource? LoadFile(string? path, int decodeWidth = 64)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
            bitmap.DecodePixelWidth = Math.Max(8, decodeWidth);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}
