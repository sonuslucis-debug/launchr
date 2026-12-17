namespace LaunchR.Core.Tests;

public class IconStoreTests
{
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] IcoHeader = [0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0, 0];
    private static readonly byte[] JpegHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];
    private static readonly byte[] BmpHeader = [0x42, 0x4D, 0, 0, 0, 0, 0, 0];

    [Fact]
    public void ImportIcon_CopiesIntoIconsDirectory_AndReplacesPreviousExtension()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        var png = Path.Combine(temp.Path, "source.png");
        var ico = Path.Combine(temp.Path, "source.ico");
        File.WriteAllBytes(png, PngHeader);
        File.WriteAllBytes(ico, IcoHeader);

        var first = store.ImportIcon("abc123", png);
        Assert.Equal("collection-abc123.png", first);
        var firstPath = store.IconsDirectory + Path.DirectorySeparatorChar + first;
        Assert.True(File.Exists(firstPath));

        var second = store.ImportIcon("abc123", ico);
        Assert.Equal("collection-abc123.ico", second);
        Assert.False(File.Exists(firstPath));
        Assert.True(File.Exists(Path.Combine(store.IconsDirectory, second)));
        Assert.NotNull(store.ResolveIconPath(new CollectionConfig { Id = "abc123", IconFile = second }));
        Assert.Null(store.ResolveIconPath(new CollectionConfig { Id = "abc123", IconFile = "collection-abc123.png" }));
        Assert.Null(store.ResolveIconPath(new CollectionConfig { Id = "abc123", IconFile = null }));
    }

    [Fact]
    public void ImportIcon_AcceptsJpegAndBmp()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        foreach (var (name, bytes) in new[] { ("a.jpg", JpegHeader), ("b.bmp", BmpHeader) })
        {
            var source = Path.Combine(temp.Path, name);
            File.WriteAllBytes(source, bytes);
            var stored = store.ImportIcon("c1", source);
            Assert.EndsWith(Path.GetExtension(name), stored);
        }
    }

    [Fact]
    public void ImportIcon_RejectsUnsupportedOrFakeImages()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        var gif = Path.Combine(temp.Path, "icon.gif");
        File.WriteAllBytes(gif, "GIF89a"u8.ToArray());
        Assert.Throws<ArgumentException>(() => store.ImportIcon("c1", gif));

        var fakePng = Path.Combine(temp.Path, "fake.png");
        File.WriteAllText(fakePng, "not an image");
        Assert.Throws<InvalidDataException>(() => store.ImportIcon("c1", fakePng));

        Assert.Throws<FileNotFoundException>(() => store.ImportIcon("c1", Path.Combine(temp.Path, "missing.png")));
    }

    [Fact]
    public void ImportIcon_SanitizesIds_AndRemoveIconsDeletesFiles()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        var png = Path.Combine(temp.Path, "source.png");
        File.WriteAllBytes(png, PngHeader);

        var stored = store.ImportIcon("..\\evil/id!", png);
        Assert.Equal("collection-evilid.png", stored);
        Assert.True(File.Exists(Path.Combine(store.IconsDirectory, stored)));

        store.RemoveIconsFor("..\\evil/id!");
        Assert.False(File.Exists(Path.Combine(store.IconsDirectory, stored)));
        store.RemoveIconsFor("unknown");
    }

    [Fact]
    public void ImportPng_StoresExtractedIconData_ReplacingOtherFormats()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        var ico = Path.Combine(temp.Path, "old.ico");
        File.WriteAllBytes(ico, IcoHeader);
        var oldName = store.ImportIcon("col1", ico);

        var payload = PngHeader.Concat(new byte[] { 1, 2, 3, 4 }).ToArray();
        var stored = store.ImportPng("col1", payload);

        Assert.Equal("collection-col1.png", stored);
        Assert.Equal(payload, File.ReadAllBytes(Path.Combine(store.IconsDirectory, stored)));
        Assert.False(File.Exists(Path.Combine(store.IconsDirectory, oldName)));
        Assert.NotNull(store.ResolveIconPath(new CollectionConfig { IconFile = stored }));
        Assert.False(File.Exists(Path.Combine(store.IconsDirectory, stored + ".tmp")));

        var again = store.ImportPng("..\\evil/id!", payload);
        Assert.Equal("collection-evilid.png", again);
    }

    [Fact]
    public void ImportPng_RejectsDataThatIsNotAPng()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));

        Assert.Throws<InvalidDataException>(() => store.ImportPng("c1", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
        Assert.Throws<InvalidDataException>(() => store.ImportPng("c1", IcoHeader));
        Assert.Throws<InvalidDataException>(() => store.ImportPng("c1", null!));
        Assert.False(Directory.Exists(store.IconsDirectory));
    }

    [Fact]
    public void ResolveIconPath_IgnoresPathTraversalInIconFile()
    {
        using var temp = new TempDir();
        var store = new IconStore(Path.Combine(temp.Path, "icons"));
        Directory.CreateDirectory(temp.Path);
        var outside = Path.Combine(temp.Path, "outside.png");
        File.WriteAllBytes(outside, PngHeader);

        Assert.Null(store.ResolveIconPath(new CollectionConfig { IconFile = "..\\outside.png" })); // looks in icons dir, file not there
    }
}
