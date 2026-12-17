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
    public void Launch_DoesNotCreateAnyAutostartEntry()
    {
        using var app = new TestApp(null, new[] { "--manager" });
        app.Manager();
        app.WaitForConfig(c => c.Collections.Count == 1);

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
}
