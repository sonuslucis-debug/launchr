using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using LaunchR.Core;

namespace LaunchR.UiTests;

public class PopupTests
{
    private const string CollectionAppIdPrefix = "SonusLucis.LaunchR.Collection.";

    private static LaunchRConfig InternetConfig()
    {
        var config = TestData.ConfigWithCollections("Internet");
        var collection = config.Collections[0];
        collection.AddApp("Google", "https://www.google.com/", id: "net1");
        collection.AddApp("GitHub", "https://github.com/", id: "net2");
        collection.AddApp("YouTube", "https://www.youtube.com/", id: "net3");
        collection.AddApp("Wikipedia", "https://www.wikipedia.org/", id: "net4");
        return config;
    }

    private static string? FocusedAutomationId(TestApp app)
    {
        try
        {
            return app.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault;
        }
        catch
        {
            return null;
        }
    }

    [Fact]
    public void Popup_OpensFromTaskbarClick_AnchorsAboveTaskbar_HasTiles_AndSupportsKeyboard()
    {
        using var app = new TestApp(InternetConfig(), new[] { "--manager" });
        app.Manager();

        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;
        var buttonRect = TestApp.RectOf(app.TaskbarButton(aumid));

        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Internet");
        var popupRect = TestApp.RectOf(popup);

        Assert.True(popupRect.Bottom <= buttonRect.Top + 3,
            $"Popup bottom ({popupRect.Bottom}) should sit above the taskbar (top {buttonRect.Top}).");
        var buttonCentre = buttonRect.Left + buttonRect.Width / 2;
        var popupCentre = popupRect.Left + popupRect.Width / 2;
        Assert.InRange(Math.Abs(buttonCentre - popupCentre), 0, 60);

        foreach (var (appId, name) in new[]
                 {
                     ("net1", "Google"), ("net2", "GitHub"), ("net3", "YouTube"), ("net4", "Wikipedia"),
                 })
        {
            var tile = app.FindChild(popup, "AppTile_" + appId);
            Assert.Equal(name, tile.Name);
            Assert.Equal(ControlType.Button, tile.ControlType);
        }

        TestApp.WaitUntil(() => FocusedAutomationId(app) == "AppTile_net1", 4000, "first tile to receive keyboard focus");
        Keyboard.Press(VirtualKeyShort.RIGHT);
        TestApp.WaitUntil(() => FocusedAutomationId(app) == "AppTile_net2", 2500, "focus to move right");
        Keyboard.Press(VirtualKeyShort.HOME);
        TestApp.WaitUntil(() => FocusedAutomationId(app) == "AppTile_net1", 2500, "Home to focus the first tile");
        Keyboard.Press(VirtualKeyShort.END);
        TestApp.WaitUntil(() => FocusedAutomationId(app) == "AppTile_net4", 2500, "End to focus the last tile");

        Keyboard.Press(VirtualKeyShort.ESCAPE);
        app.WaitForPopupClosed("Internet");
    }

    [Fact]
    public void Popup_TileClick_LaunchesTarget_ClosesPopup_AndPlaysYeahOverlay()
    {
        var config = TestData.ConfigWithCollections("Tools");
        using var app = new TestApp(config, new[] { "--manager" }, start: false);
        var script = TestData.CreateMarkerLauncher(app.DataDir);
        config.Collections[0].AddApp("Marker", script, id: "marker");
        new ConfigStore(app.DataDir).Save(config);
        app.Start("--manager");
        app.Manager();

        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;
        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Tools");

        var tile = app.FindChild(popup, "AppTile_marker");
        Assert.Equal("Marker", tile.Name);
        tile.AsButton().Invoke();

        var markerPath = Path.Combine(app.DataDir, "marker.txt");
        TestApp.WaitUntil(() => File.Exists(markerPath), 8000, "the launched script to create its marker file");
        app.WaitForPopupClosed("Tools");

        var overlay = TestApp.WaitFor(() => app.TryFindTopLevel("YeahOverlay"), el => el is not null, 4000, "'Yeah!' overlay");
        Assert.NotNull(overlay);
        TestApp.WaitUntil(() => app.TryFindTopLevel("YeahOverlay") is null, 5000, "'Yeah!' overlay to finish and close");
    }

    [Fact]
    public void Popup_WithYeahDisabled_LaunchesWithoutOverlay()
    {
        var config = TestData.ConfigWithCollections("Tools");
        config.Settings.ShowYeah = false;
        using var app = new TestApp(config, new[] { "--manager" }, start: false);
        var script = TestData.CreateMarkerLauncher(app.DataDir);
        config.Collections[0].AddApp("Marker", script, id: "marker");
        new ConfigStore(app.DataDir).Save(config);
        app.Start("--manager");
        app.Manager();

        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;
        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Tools");
        app.FindChild(popup, "AppTile_marker").AsButton().Invoke();

        var markerPath = Path.Combine(app.DataDir, "marker.txt");
        TestApp.WaitUntil(() => File.Exists(markerPath), 8000, "the launched script to create its marker file");
        app.WaitForPopupClosed("Tools");

        var until = DateTime.UtcNow.AddMilliseconds(900);
        while (DateTime.UtcNow < until)
        {
            Assert.Null(app.TryFindTopLevel("YeahOverlay"));
            Thread.Sleep(70);
        }
    }

    [Fact]
    public void Popup_MissingTarget_ShowsInlineError_AndStaysOpen()
    {
        var config = TestData.ConfigWithCollections("Broken");
        var missing = Path.Combine(Path.GetTempPath(), "launchr-missing-" + Guid.NewGuid().ToString("N") + ".exe");
        config.Collections[0].AddApp("Ghost", missing, id: "ghost");

        using var app = new TestApp(config, new[] { "--manager" });
        app.Manager();
        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;

        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Broken");
        app.FindChild(popup, "AppTile_ghost").AsButton().Invoke();

        var error = TestApp.WaitFor(() => app.TryFindChild(popup, "PopupError"), el => el is not null, 4000, "inline launch error");
        Assert.Contains("Target not found", error.Name);
        Assert.True(TestApp.IsPopupOnScreen(app.TryFindCollectionWindow("Broken")), "The popup should stay open after a failed launch.");

        Keyboard.Press(VirtualKeyShort.ESCAPE);
        app.WaitForPopupClosed("Broken");
    }

    [Fact]
    public void Popup_TaskbarButtonToggles_AndSwitchesBetweenCollections()
    {
        var config = TestData.ConfigWithCollections("One", "Two");
        config.Collections[0].AddApp("Example One", "https://example.com/", id: "a1");
        config.Collections[1].AddApp("Example Two", "https://example.org/", id: "a2");

        using var app = new TestApp(config, new[] { "--manager" });
        app.Manager();
        var ids = app.ReadConfig().Collections.ToDictionary(c => c.Name, c => CollectionAppIdPrefix + c.Id);

        app.ClickTaskbarButton(ids["One"]);
        app.WaitForPopupOpen("One");

        // Clicking another collection's taskbar button closes the first popup and opens the second.
        app.ClickTaskbarButton(ids["Two"]);
        app.WaitForPopupOpen("Two");
        app.WaitForPopupClosed("One");

        // Clicking the open collection's button again toggles its popup closed.
        app.ClickTaskbarButton(ids["Two"]);
        app.WaitForPopupClosed("Two");
    }

    [Fact]
    public void Popup_WithManyApps_StaysAboveTaskbar_AndAllowsScrolling()
    {
        var config = TestData.ConfigWithCollections("Lots");
        for (var i = 0; i < 21; i++)
            config.Collections[0].AddApp($"Site {i + 1}", $"https://example.com/{i}", id: $"app{i}");

        using var app = new TestApp(config, new[] { "--manager" });
        app.Manager();
        var id = app.ReadConfig().Collections[0].Id;
        var aumid = CollectionAppIdPrefix + id;
        var buttonRect = TestApp.RectOf(app.TaskbarButton(aumid));
        var scale = buttonRect.Height / 48.0; // taskbar button is 48 DIP tall

        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Lots");
        var popupRect = TestApp.RectOf(popup);

        // Four columns, at most five visible rows (62 + 5*94 + 2 = 534 DIP) plus 18 DIP for the scrollbar.
        Assert.InRange(popupRect.Width, (int)(384 * scale) - 8, (int)(384 * scale) + 12);
        Assert.InRange(popupRect.Height, (int)(520 * scale) - 8, (int)(536 * scale) + 8);
        Assert.True(popupRect.Bottom <= buttonRect.Top + 3, "A tall popup must still sit above the taskbar.");
        Assert.True(popupRect.Top >= 0, "The popup must not extend above the top of the screen.");

        var tiles = popup.FindAllDescendants(app.Cf.ByControlType(ControlType.Button))
            .Count(b => (b.Properties.AutomationId.ValueOrDefault ?? "").StartsWith("AppTile_", StringComparison.Ordinal));
        Assert.Equal(21, tiles);

        Keyboard.Press(VirtualKeyShort.ESCAPE);
        app.WaitForPopupClosed("Lots");
    }

    [Fact]
    public void Popup_EditButton_OpensManagerForThatCollection()
    {
        using var app = new TestApp(InternetConfig());

        // Starting without --manager opens the first collection's popup.
        var popup = app.WaitForPopupOpen("Internet");
        app.FindChild(popup, "BtnPopupEdit").AsButton().Invoke();

        var manager = app.Manager();
        app.WaitForPopupClosed("Internet");
        Assert.Equal("Internet", app.FindChild(manager, "TxtCollectionName").AsTextBox().Text);
    }
}
