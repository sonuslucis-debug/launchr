namespace LaunchR.Core.Tests;

public class TargetInfoTests
{
    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://example.com/a/b?c=d", true)]
    [InlineData("mailto:someone@example.com", true)]
    [InlineData("shell:AppsFolder\\SomeApp!App", true)]
    [InlineData("ms-settings:display", true)]
    [InlineData(@"C:\Program Files\App\app.exe", false)]
    [InlineData(@"\\server\share\app.lnk", false)]
    [InlineData("app.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsUrl_DetectsUrlsAndPaths(string? target, bool expected)
    {
        Assert.Equal(expected, TargetInfo.IsUrl(target));
    }

    [Theory]
    [InlineData("https://www.example.com/path", "example.com")]
    [InlineData("https://docs.github.com/en", "docs.github.com")]
    [InlineData("mailto:hello@example.com?subject=Hi", "hello@example.com")]
    [InlineData(@"C:\Apps\My Editor\editor.exe", "editor")]
    [InlineData(@"C:\Users\me\Desktop\Internet.lnk", "Internet")]
    [InlineData("shell:AppsFolder\\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App")]
    [InlineData("", "New App")]
    public void DeriveName_ProducesFriendlyNames(string target, string expected)
    {
        Assert.Equal(expected, TargetInfo.DeriveName(target));
    }

    [Fact]
    public void TargetExists_ChecksFilesAndUrls()
    {
        using var temp = new TempDir();
        var file = Path.Combine(temp.Path, "app.exe");
        File.WriteAllText(file, "");

        Assert.True(TargetInfo.TargetExists(file));
        Assert.False(TargetInfo.TargetExists(Path.Combine(temp.Path, "missing.exe")));
        Assert.True(TargetInfo.TargetExists("https://example.com"));
        Assert.False(TargetInfo.TargetExists(""));
    }

    [Fact]
    public void NormalizeTargetKey_IsCaseInsensitiveAndIgnoresTrailingSeparators()
    {
        using var temp = new TempDir();
        var a = Path.Combine(temp.Path, "App.EXE");
        var b = Path.Combine(temp.Path, "app.exe");
        Assert.Equal(TargetInfo.NormalizeTargetKey(a), TargetInfo.NormalizeTargetKey(b));
        Assert.Equal(TargetInfo.NormalizeTargetKey("https://Example.com/a/"), TargetInfo.NormalizeTargetKey("https://example.com/a"));
    }
}
