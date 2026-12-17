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
            // Read the bytes and decode from a stream. Loading via UriSource would let WPF's
            // image cache return the previous image when a collection's icon file is replaced
            // (same file name) after choosing another icon, leaving the preview/taskbar stale.
            var bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes);
            // StreamSource has no URI, so WPF's URI-keyed image cache is not involved at all.
            // (Do not set BitmapCreateOptions.IgnoreImageCache here: without a Uri that throws.)
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.DecodePixelWidth = Math.Max(8, decodeWidth);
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
