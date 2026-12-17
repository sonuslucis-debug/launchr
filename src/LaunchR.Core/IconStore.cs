namespace LaunchR.Core;

/// <summary>Manages custom collection icons stored next to collections.json.</summary>
public sealed class IconStore
{
    private static readonly string[] Allowed = [".png", ".ico", ".jpg", ".jpeg", ".bmp"];

    public IconStore(string iconsDirectory)
    {
        if (string.IsNullOrWhiteSpace(iconsDirectory))
            throw new ArgumentException("An icons directory is required.", nameof(iconsDirectory));
        IconsDirectory = Path.GetFullPath(iconsDirectory);
    }

    public string IconsDirectory { get; }

    public static bool IsSupportedExtension(string path) =>
        Allowed.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Copies <paramref name="sourcePath"/> into the icons directory for the collection,
    /// replacing any previous custom icon. Returns the stored file name.
    /// </summary>
    public string ImportIcon(string collectionId, string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            throw new FileNotFoundException("The chosen icon file could not be found.", sourcePath);

        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!IsSupportedExtension(sourcePath))
            throw new ArgumentException("Unsupported icon format. Choose a PNG, ICO, JPG or BMP image.");

        if (!LooksLikeSupportedImage(sourcePath))
            throw new InvalidDataException("That file does not look like a valid PNG, ICO, JPG or BMP image.");

        Directory.CreateDirectory(IconsDirectory);
        var safeId = SanitizeId(collectionId);
        var fileName = $"collection-{safeId}{extension}";
        var destination = Path.Combine(IconsDirectory, fileName);

        if (!string.Equals(Path.GetFullPath(sourcePath), destination, StringComparison.OrdinalIgnoreCase))
        {
            var temp = destination + ".tmp";
            File.Copy(sourcePath, temp, overwrite: true);
            File.Move(temp, destination, overwrite: true);
        }

        RemoveIconsFor(collectionId, keepFileName: fileName);
        return fileName;
    }

    /// <summary>
    /// Stores PNG image data (for example an icon extracted from a DLL or EXE) as the collection's
    /// custom icon, replacing any previous custom icon. Returns the stored file name.
    /// </summary>
    public string ImportPng(string collectionId, byte[] pngBytes)
    {
        if (pngBytes is null || pngBytes.Length < 8 ||
            pngBytes[0] != 0x89 || pngBytes[1] != 0x50 || pngBytes[2] != 0x4E || pngBytes[3] != 0x47 ||
            pngBytes[4] != 0x0D || pngBytes[5] != 0x0A || pngBytes[6] != 0x1A || pngBytes[7] != 0x0A)
            throw new InvalidDataException("The icon data is not a valid PNG image.");

        Directory.CreateDirectory(IconsDirectory);
        var safeId = SanitizeId(collectionId);
        var fileName = $"collection-{safeId}.png";
        var destination = Path.Combine(IconsDirectory, fileName);
        var temp = destination + ".tmp";
        File.WriteAllBytes(temp, pngBytes);
        File.Move(temp, destination, overwrite: true);
        RemoveIconsFor(collectionId, keepFileName: fileName);
        return fileName;
    }

    public void RemoveIconsFor(string collectionId, string? keepFileName = null)
    {
        if (!Directory.Exists(IconsDirectory))
            return;

        var safeId = SanitizeId(collectionId);
        foreach (var file in Directory.EnumerateFiles(IconsDirectory, $"collection-{safeId}.*"))
        {
            if (keepFileName is not null &&
                string.Equals(Path.GetFileName(file), keepFileName, StringComparison.OrdinalIgnoreCase))
                continue;
            try
            {
                File.Delete(file);
            }
            catch
            {
                // Best effort; an orphaned icon file is harmless.
            }
        }
    }

    /// <summary>Returns the absolute icon path when it exists, otherwise null.</summary>
    public string? ResolveIconPath(CollectionConfig collection)
    {
        if (string.IsNullOrWhiteSpace(collection.IconFile))
            return null;
        var fileName = Path.GetFileName(collection.IconFile);
        if (string.IsNullOrWhiteSpace(fileName))
            return null;
        var path = Path.Combine(IconsDirectory, fileName);
        return File.Exists(path) ? path : null;
    }

    private static string SanitizeId(string id)
    {
        var chars = (id ?? "").Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray();
        return chars.Length == 0 ? "collection" : new string(chars);
    }

    private static bool LooksLikeSupportedImage(string path)
    {
        Span<byte> header = stackalloc byte[8];
        using var stream = File.OpenRead(path);
        var read = stream.Read(header);
        if (read < 2)
            return false;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return true;

        // ICO: 00 00 01 00
        if (header[0] == 0x00 && header[1] == 0x00 && read >= 4 && header[2] == 0x01 && header[3] == 0x00)
            return true;

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && read >= 3 && header[2] == 0xFF)
            return true;

        // BMP: "BM"
        if (header[0] == 0x42 && header[1] == 0x4D)
            return true;

        return false;
    }
}
