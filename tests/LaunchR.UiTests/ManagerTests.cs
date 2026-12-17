using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using LaunchR.Core;

namespace LaunchR.UiTests;

public class ManagerTests
{
    private const string TestIconPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAJ0lEQVR4nGP4////f63ls/+TSzNQohkEGEZd8H80DP6PhsH/wRAGAGTQM644LJelAAAAAElFTkSuQmCC";

    private static TestApp StartManager(LaunchRConfig? seed = null) =>
        new(seed, new[] { "--manager" });

    [Fact]
    public void FirstRun_CreatesDefaultCollection_AndShowsTaskbarButton()
    {
        using var app = StartManager();
        var manager = app.Manager();

        var nameBox = app.FindChild(manager, "TxtCollectionName").AsTextBox();
        Assert.Equal("My Apps", nameBox.Text);

        var list = app.FindChild(manager, "CollectionsList").AsListBox();
        Assert.Single(list.Items);
        Assert.Equal("My Apps", list.Items[0].Name);

        app.WaitForConfig(c => c.Collections.Count == 1 && c.Collections[0].Name == "My Apps", what: "default collection saved");
        var id = app.ReadConfig().Collections[0].Id;
        var button = app.TaskbarButton("SonusLucis.LaunchR.Collection." + id);
        Assert.StartsWith("My Apps", button.Name);

        // First run must not open the popup for the new collection.
        Assert.False(TestApp.IsPopupOnScreen(app.TryFindCollectionWindow("My Apps")));
    }

    [Fact]
    public void TaskbarButtons_AreSeparateForEachCollection()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet", "Audio", "Art & Design"));
        app.Manager();
        app.WaitForConfig(c => c.Collections.Count == 3);

        var rects = new List<System.Drawing.Rectangle>();
        foreach (var collection in app.ReadConfig().Collections)
        {
            var button = app.TaskbarButton("SonusLucis.LaunchR.Collection." + collection.Id);
            Assert.StartsWith(collection.Name + " -", button.Name);
            rects.Add(TestApp.RectOf(button));
        }

        for (var i = 0; i < rects.Count; i++)
        {
            for (var j = i + 1; j < rects.Count; j++)
                Assert.False(rects[i].IntersectsWith(rects[j]), "Collection taskbar buttons must be separate");
        }
    }

    [Fact]
    public void RenameCollection_UpdatesListConfigAndPopupTitle()
    {
        var seed = TestData.ConfigWithCollections("Internet");
        using var app = StartManager(seed);
        var manager = app.Manager();

        var nameBox = app.FindChild(manager, "TxtCollectionName");
        nameBox.Patterns.Value.Pattern.SetValue("Web & Email");
        nameBox.Focus();
        Thread.Sleep(150);
        Keyboard.Press(VirtualKeyShort.ENTER);

        app.WaitForConfig(c => c.Collections[0].Name == "Web & Email", what: "rename persisted");
        var list = app.FindChild(manager, "CollectionsList").AsListBox();
        Assert.Equal("Web & Email", list.Items[0].Name);

        var id = app.ReadConfig().Collections[0].Id;
        var aumid = "SonusLucis.LaunchR.Collection." + id;

        // The popup title follows the rename as well.
        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Web & Email");
        var title = app.FindChild(popup, "PopupTitle");
        Assert.Equal("WEB & EMAIL", title.Name);
        Keyboard.Press(VirtualKeyShort.ESCAPE);
        app.WaitForPopupClosed("Web & Email");
    }

    [Fact]
    public void ShowYeahToggle_PersistsToDisk()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();
        var checkBox = app.FindChild(manager, "ChkShowYeah").AsCheckBox();
        Assert.True(checkBox.IsChecked);

        checkBox.Patterns.Toggle.Pattern.Toggle();
        app.WaitForConfig(c => !c.Settings.ShowYeah, what: "Yeah setting disabled");
        Assert.False(app.FindChild(manager, "ChkShowYeah").AsCheckBox().IsChecked);

        app.FindChild(manager, "ChkShowYeah").Patterns.Toggle.Pattern.Toggle();
        app.WaitForConfig(c => c.Settings.ShowYeah, what: "Yeah setting re-enabled");
    }

    [Fact]
    public void AccentColour_IsSelectedAndPersisted()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();

        app.FindChild(manager, "Accent_Teal").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].AccentColor == "#2AA79B", what: "accent colour saved");
        Assert.Contains("Teal", app.FindChild(manager, "AccentNameText").Name);

        app.FindChild(manager, "Accent_Default").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].AccentColor is null, what: "accent reset to default");
        Assert.Contains("Default", app.FindChild(manager, "AccentNameText").Name);
    }

    [Fact]
    public void NewCollection_ThenDeleteWithConfirmation()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();

        app.FindChild(manager, "BtnNewCollection").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections.Count == 2, what: "second collection created");

        var list = app.FindChild(manager, "CollectionsList").AsListBox();
        Assert.Equal(2, list.Items.Length);
        Assert.Equal("New Collection", list.Items[1].Name);

        var nameBox = app.FindChild(manager, "TxtCollectionName");
        nameBox.Patterns.Value.Pattern.SetValue("Utilities");
        nameBox.Focus();
        Thread.Sleep(150);
        Keyboard.Press(VirtualKeyShort.ENTER);
        app.WaitForConfig(c => c.Collections.Any(x => x.Name == "Utilities"), what: "new collection renamed");

        // Cancel keeps the collection. (The modal layer contains Cancel/Delete buttons only while open.)
        app.FindChild(manager, "BtnDeleteCollection").AsButton().Invoke();
        app.FindChild(manager, "BtnConfirmCancel");
        Assert.Contains("Utilities", app.FindChild(manager, "ConfirmMessage").Name);
        app.FindChild(manager, "BtnConfirmCancel").AsButton().Invoke();
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnConfirmCancel") is null, 3000, "confirm dialog hidden");
        Assert.Equal(2, app.ReadConfig().Collections.Count);

        // Confirm deletes the collection, its taskbar button and its config entry.
        var utilities = app.ReadConfig().Collections.First(c => c.Name == "Utilities");
        app.FindChild(manager, "BtnDeleteCollection").AsButton().Invoke();
        app.FindChild(manager, "BtnConfirmDelete").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections.Count == 1 && c.Collections[0].Name == "Internet", what: "collection deleted");
        TestApp.WaitUntil(
            () => app.TryFindTaskbarButton("SonusLucis.LaunchR.Collection." + utilities.Id) is null,
            4000,
            "deleted collection's taskbar button to disappear");
        var remaining = app.FindChild(manager, "CollectionsList").AsListBox();
        Assert.Single(remaining.Items);
        Assert.Equal("Internet", remaining.Items[0].Name);
    }

    [Fact]
    public void AddEditReorderAndRemoveApps_WithFileDialogAndPersistence()
    {
        var seed = TestData.ConfigWithCollections("Tools");
        seed.Collections[0].AddApp("First", "https://example.com/first", id: "app-first");
        seed.Collections[0].AddApp("Second", "https://example.com/second", id: "app-second");

        using var app = new TestApp(seed, new[] { "--manager" }, start: false);
        var script = TestData.CreateMarkerLauncher(app.DataDir);
        app.Start("--manager");
        var manager = app.Manager();

        // Add via the Open dialog.
        app.FindChild(manager, "BtnAddApps").AsButton().Invoke();
        app.ChooseFile("Add apps to collection", script);
        app.WaitForConfig(c => c.Collections[0].Apps.Count == 3, what: "app added from dialog");

        var config = app.ReadConfig();
        Assert.Equal(3, config.Collections[0].Apps.Count);
        Assert.Equal("launch-test", config.Collections[0].Apps[2].Name);
        Assert.Equal(script, config.Collections[0].Apps[2].Target);
        Assert.Equal(3, app.FindChild(manager, "AppsList").AsListBox().Items.Length);

        // Edit the first app.
        var appsList = app.FindChild(manager, "AppsList").AsListBox();
        appsList.Items[0].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "BtnEditApp").IsEnabled, 3000, "Edit enabled");
        app.FindChild(manager, "BtnEditApp").AsButton().Invoke();
        app.FindChild(manager, "BtnEditSave");
        app.FindChild(manager, "TxtEditName").Patterns.Value.Pattern.SetValue("Renamed First");
        app.FindChild(manager, "TxtEditArgs").Patterns.Value.Pattern.SetValue("--flag");
        app.FindChild(manager, "BtnEditSave").AsButton().Invoke();
        app.WaitForConfig(
            c => c.Collections[0].Apps[0].Name == "Renamed First" && c.Collections[0].Apps[0].Arguments == "--flag",
            what: "app edit saved");
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnEditSave") is null, 3000, "edit dialog closed");

        // Reorder: move the second app up.
        appsList = app.FindChild(manager, "AppsList").AsListBox();
        Assert.Equal("Renamed First", appsList.Items[0].Name);
        appsList.Items[1].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "BtnMoveAppUp").IsEnabled, 3000, "Move up enabled");
        app.FindChild(manager, "BtnMoveAppUp").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].Apps[0].Name == "Second", what: "app moved up");
        appsList = app.FindChild(manager, "AppsList").AsListBox();
        Assert.Equal("Second", appsList.Items[0].Name);
        Assert.Equal("Renamed First", appsList.Items[1].Name);
        Assert.Equal("launch-test", appsList.Items[2].Name);

        // Remove the last app.
        appsList.Items[2].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "BtnRemoveApp").IsEnabled, 3000, "Remove enabled");
        app.FindChild(manager, "BtnRemoveApp").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].Apps.Count == 2, what: "app removed");
        Assert.Equal(2, app.FindChild(manager, "AppsList").AsListBox().Items.Length);
    }

    [Fact]
    public void ChooseAndResetCustomIcon_PersistsAndUpdatesFiles()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Art"));
        var manager = app.Manager();
        var source = Path.Combine(app.DataDir, "custom-icon.png");
        File.WriteAllBytes(source, Convert.FromBase64String(TestIconPngBase64));

        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", source);
        app.WaitForConfig(c => !string.IsNullOrWhiteSpace(c.Collections[0].IconFile), what: "icon imported");

        var iconFile = app.ReadConfig().Collections[0].IconFile!;
        Assert.Equal("collection-" + app.ReadConfig().Collections[0].Id + ".png", iconFile);
        var storedPath = Path.Combine(app.DataDir, "icons", iconFile);
        Assert.True(File.Exists(storedPath));

        TestApp.WaitUntil(() => app.FindChild(manager, "BtnResetIcon").IsEnabled, 4000, "Reset icon enabled");
        app.FindChild(manager, "BtnResetIcon").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconFile is null, what: "icon reset");
        TestApp.WaitUntil(() => !File.Exists(storedPath), 4000, "custom icon file removed");
        Assert.False(app.FindChild(manager, "BtnResetIcon").IsEnabled);
    }
}
