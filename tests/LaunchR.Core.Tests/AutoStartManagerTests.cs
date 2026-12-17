using System.Runtime.Versioning;
using Microsoft.Win32;

namespace LaunchR.Core.Tests;

[SupportedOSPlatform("windows")]
public class AutoStartManagerTests : IDisposable
{
    private readonly string _rootKeyPath = $@"Software\LaunchR.Tests.AutoStart.{Guid.NewGuid():N}";
    private readonly string _runKeyPath;

    public AutoStartManagerTests()
    {
        _runKeyPath = _rootKeyPath + @"\Run";
    }

    public void Dispose()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(_rootKeyPath, throwOnMissingSubKey: false);
        }
        catch
        {
            // Best-effort cleanup of the isolated test registry key.
        }
    }

    private AutoStartManager NewManager(string? valueName = null) => new(_runKeyPath, valueName);

    [Fact]
    public void Defaults_PointAtThePerUserRunKey()
    {
        var manager = new AutoStartManager();
        Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Run", manager.RunKeyPath);
        Assert.Equal("LaunchR", manager.ValueName);
    }

    [Fact]
    public void InitiallyDisabled_GetCommandReturnsNull_AndDisableIsSafe()
    {
        var manager = NewManager();
        Assert.False(manager.IsEnabled());
        Assert.Null(manager.GetCommand());

        manager.Disable();
        manager.Disable();
        Assert.False(manager.IsEnabled());
    }

    [Fact]
    public void Enable_WritesQuotedPathWithSilentArgument_AndDisableRemovesIt()
    {
        var manager = NewManager();
        const string exe = @"C:\Program Files\LaunchR\LaunchR.exe";

        manager.Enable(exe);

        Assert.True(manager.IsEnabled());
        Assert.Equal("\"C:\\Program Files\\LaunchR\\LaunchR.exe\" --silent", manager.GetCommand());
        using (var key = Registry.CurrentUser.OpenSubKey(_runKeyPath))
        {
            Assert.NotNull(key);
            Assert.Equal("\"C:\\Program Files\\LaunchR\\LaunchR.exe\" --silent", key!.GetValue("LaunchR"));
            Assert.Equal(RegistryValueKind.String, key.GetValueKind("LaunchR"));
        }

        manager.Disable();

        Assert.False(manager.IsEnabled());
        Assert.Null(manager.GetCommand());
        Assert.False(Registry.CurrentUser.OpenSubKey(_runKeyPath)?.GetValue("LaunchR") is string);
    }

    [Fact]
    public void Enable_AgainUpdatesTheRegisteredPath()
    {
        var manager = NewManager();
        manager.Enable(@"C:\Old\LaunchR.exe");
        manager.Enable(@"D:\New Folder\LaunchR.exe");

        Assert.Equal("\"D:\\New Folder\\LaunchR.exe\" --silent", manager.GetCommand());
        Assert.Single(Registry.CurrentUser.OpenSubKey(_runKeyPath)!.GetValueNames());
    }

    [Fact]
    public void CustomValueName_IsUsedForWriteReadAndDelete()
    {
        var manager = NewManager("LaunchR Test");
        manager.Enable(@"C:\Apps\LaunchR.exe");

        using (var key = Registry.CurrentUser.OpenSubKey(_runKeyPath))
            Assert.Equal("\"C:\\Apps\\LaunchR.exe\" --silent", key!.GetValue("LaunchR Test") as string);

        manager.Disable();
        Assert.False(manager.IsEnabled());
        Assert.DoesNotContain("LaunchR Test", Registry.CurrentUser.OpenSubKey(_runKeyPath)?.GetValueNames() ?? Array.Empty<string>());
    }

    [Theory]
    [InlineData(@"C:\Apps\LaunchR.exe", null, "\"C:\\Apps\\LaunchR.exe\"")]
    [InlineData(@"C:\Apps\LaunchR.exe", "", "\"C:\\Apps\\LaunchR.exe\"")]
    [InlineData(@"C:\Apps\LaunchR.exe", "  --silent  ", "\"C:\\Apps\\LaunchR.exe\" --silent")]
    [InlineData("  \"C:\\My Apps\\LaunchR.exe\"  ", "--quiet", "\"C:\\My Apps\\LaunchR.exe\" --quiet")]
    public void BuildCommand_QuotesThePathAndTrimsArguments(string exe, string? args, string expected)
    {
        Assert.Equal(expected, AutoStartManager.BuildCommand(exe, args));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\"\"")]
    public void BuildCommand_RequiresAnExecutablePath(string exe)
    {
        Assert.Throws<ArgumentException>(() => AutoStartManager.BuildCommand(exe));
    }

    [Theory]
    [InlineData("\"C:\\Apps\\LaunchR.exe\" --silent", @"C:\Apps\LaunchR.exe")]
    [InlineData("\"C:\\Apps\\LaunchR.exe\"", @"C:\Apps\LaunchR.exe")]
    [InlineData(@"C:\Apps\LaunchR.exe --silent", @"C:\Apps\LaunchR.exe")]
    [InlineData(@"C:\Apps\LaunchR.exe", @"C:\Apps\LaunchR.exe")]
    [InlineData("", null)]
    [InlineData("\"unterminated", null)]
    public void GetExecutablePath_ParsesCommonCommandShapes(string command, string? expected)
    {
        Assert.Equal(expected, AutoStartManager.GetExecutablePath(command));
    }
}
