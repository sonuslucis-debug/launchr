using FlaUI.Core.AutomationElements;
using LaunchR.Core;
using Microsoft.Win32;

namespace LaunchR.UiTests;

public class TaskbarAndInstanceTests
{
    private const string CollectionAppIdPrefix = "SonusLucis.LaunchR.Collection.";

    private static LaunchRConfig OneCollection(string name = "Internet")
    {
        var config = TestData.ConfigWithCollections(name);
        config.Collections[0].AddApp("Docs", "https://example.com/docs", id: "docs");
        return config;
    }

    [Fact]
    public void SecondLaunch_BringsUpManager_AndClosesOpenPopup()
    {
        using var app = new TestApp(OneCollection());

        // Seed data exists, so a normal launch shows the first collection's popup.
        app.WaitForPopupOpen("Internet");

        var second = TestApp.StartSecondInstance(app.DataDir);
        Assert.True(second.WaitForExit(8000), "The second instance should hand over and exit.");

        var manager = app.Manager();
        app.WaitForPopupClosed("Internet");
        Assert.Equal("Internet", app.FindChild(manager, "TxtCollectionName").AsTextBox().Text);
    }

    [Fact]
    public void ManagerCloseButton_HidesOnly_AndSecondLaunchReopensIt()
    {
        using var app = new TestApp(OneCollection(), new[] { "--manager" });
        var manager = app.Manager();

        manager.Patterns.Window.Pattern.Close();
        TestApp.WaitUntil(() => app.TryFindTopLevel("ManagerWindow", onScreenOnly: true) is null, 4000, "Manager window to hide");

        Assert.False(app.Process.HasExited, "Closing the Manager must not stop LaunchR.");
        var id = app.ReadConfig().Collections[0].Id;
        Assert.NotNull(app.TryFindTaskbarButton(CollectionAppIdPrefix + id));

        var second = TestApp.StartSecondInstance(app.DataDir);
        Assert.True(second.WaitForExit(8000), "The second instance should hand over and exit.");
        app.Manager();
    }

    [Fact]
    public void ExitButton_QuitsLaunchR_AndRemovesTaskbarButtons()
    {
        using var app = new TestApp(OneCollection(), new[] { "--manager" });
        var manager = app.Manager();
        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;
        Assert.NotNull(app.TryFindTaskbarButton(aumid));

        app.FindChild(manager, "BtnExit").AsButton().Invoke();

        Assert.True(app.Process.WaitForExit(8000), "LaunchR should exit when Exit LaunchR is chosen.");
        TestApp.WaitUntil(() => app.TryFindTaskbarButton(aumid) is null, 6000, "collection taskbar buttons to disappear");
    }

    [Fact]
    public void Launch_DoesNotCreateAnyAutostartEntry_WhileTheToggleIsOffByDefault()
    {
        using var app = new TestApp(null, new[] { "--manager" });
        var manager = app.Manager();
        app.WaitForConfig(c => c.Collections.Count == 1);

        var startToggle = app.FindChild(manager, "ChkStartWithWindows").AsCheckBox();
        Assert.False(startToggle.IsChecked);
        Assert.Contains("Starts on demand", app.FindChild(manager, "FooterInfo").Name);
        Assert.False(app.ReadConfig().Settings.StartWithWindows);

        using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
        {
            if (run is not null)
            {
                foreach (var valueName in run.GetValueNames())
                {
                    var data = run.GetValue(valueName) as string ?? "";
                    Assert.DoesNotContain("LaunchR.exe", data, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain(app.DataDir, data, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        Assert.False(File.Exists(Path.Combine(startupFolder, "LaunchR.lnk")));
        Assert.False(Directory.Exists(Path.Combine(startupFolder, "LaunchR")));
    }

    [Fact]
    public void StartWithWindowsToggle_AddsAndRemovesRunEntry_AndPersistsTheSetting()
    {
        var testKey = TestApp.NewAutoStartKeyPath();
        using var app = new TestApp(TestData.ConfigWithCollections("Internet"), new[] { "--manager" }, autoStartKeyPath: testKey);
        var manager = app.Manager();

        // Off by default, and nothing is registered.
        Assert.False(app.FindChild(manager, "ChkStartWithWindows").AsCheckBox().IsChecked);
        Assert.Null(app.ReadTestAutoStartCommand());

        // Enable: a quoted path to this executable with --silent is registered and saved.
        app.FindChild(manager, "ChkStartWithWindows").Patterns.Toggle.Pattern.Toggle();
        app.WaitForConfig(c => c.Settings.StartWithWindows, what: "start-with-Windows setting on");
        var expected = "\"" + TestApp.AppExe + "\" --silent";
        TestApp.WaitUntil(() => app.ReadTestAutoStartCommand() == expected, 4000, "startup Run entry to be written");
        Assert.True(app.FindChild(manager, "ChkStartWithWindows").AsCheckBox().IsChecked);
        Assert.Contains("Starts with Windows", app.FindChild(manager, "FooterInfo").Name);
        Assert.Contains("start quietly", app.FindChild(manager, "StatusText").Name);

        // Disable: the Run entry is removed and the setting is saved as off.
        app.FindChild(manager, "ChkStartWithWindows").Patterns.Toggle.Pattern.Toggle();
        app.WaitForConfig(c => !c.Settings.StartWithWindows, what: "start-with-Windows setting off");
        TestApp.WaitUntil(() => app.ReadTestAutoStartCommand() is null, 4000, "startup Run entry to be removed");
        Assert.False(app.FindChild(manager, "ChkStartWithWindows").AsCheckBox().IsChecked);
        Assert.Contains("Starts on demand", app.FindChild(manager, "FooterInfo").Name);
    }

    [Fact]
    public void StartWithWindowsSetting_RefreshesAStaleRunEntryToTheCurrentExecutableOnLaunch()
    {
        var testKey = TestApp.NewAutoStartKeyPath();
        var config = TestData.ConfigWithCollections("Internet");
        config.Settings.StartWithWindows = true;

        using var app = new TestApp(config, new[] { "--manager" }, start: false, autoStartKeyPath: testKey);
        // Simulate an entry left over from an older location of LaunchR.exe.
        app.WriteTestAutoStartCommand("\"C:\\Old Location\\LaunchR.exe\" --silent");
        app.Start("--manager");

        var manager = app.Manager();
        var expected = "\"" + TestApp.AppExe + "\" --silent";
        TestApp.WaitUntil(() => app.ReadTestAutoStartCommand() == expected, 5000, "stale startup command to be repaired");
        Assert.True(app.FindChild(manager, "ChkStartWithWindows").AsCheckBox().IsChecked);
        Assert.Contains("Starts with Windows", app.FindChild(manager, "FooterInfo").Name);
    }

    [Fact]
    public void SilentStart_CreatesTaskbarButtonsOnly_WithoutPopupOrManager()
    {
        using var app = new TestApp(TestData.ConfigWithCollections("Internet"), new[] { "--silent" });
        var id = app.ReadConfig().Collections[0].Id;
        var button = app.TaskbarButton("SonusLucis.LaunchR.Collection." + id);
        Assert.StartsWith("Internet", button.Name);

        // Give any unwanted popup/Manager enough time to appear, then check they did not.
        Thread.Sleep(700);
        Assert.False(TestApp.IsPopupOnScreen(app.TryFindCollectionWindow("Internet")));
        Assert.Null(app.TryFindTopLevel("ManagerWindow", onScreenOnly: true));

        // The running silent instance still responds to a normal second launch by showing Manager.
        var second = TestApp.StartSecondInstance(app.DataDir);
        Assert.True(second.WaitForExit(8000), "The second instance should hand over and exit.");
        var manager = app.Manager();
        Assert.False(TestApp.IsPopupOnScreen(app.TryFindCollectionWindow("Internet")));
        Assert.NotNull(manager);
    }
}
