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
        // The startup toggle is a separate setting and stays off while toggling the Yeah! option.
        Assert.False(app.FindChild(manager, "ChkStartWithWindows").AsCheckBox().IsChecked);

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
    public void RocketColour_IsSelectedAndPersisted()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();

        Assert.Equal("Rocket icon", app.IconPreviewStatus(manager));
        Assert.True(app.FindChild(manager, "IconColor_Coral").IsEnabled);
        app.FindChild(manager, "IconColor_Coral").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconColor == "#E0685A", what: "rocket colour saved");
        Assert.Contains("Coral", app.FindChild(manager, "IconColorNameText").Name);

        app.FindChild(manager, "IconColor_Default").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconColor is null, what: "rocket colour reset to default");
        Assert.Contains("Default", app.FindChild(manager, "IconColorNameText").Name);
    }

    [Fact]
    public void ChooseAndResetCustomIcon_PersistsAndUpdatesFiles_AndSuspendsRocketColour()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Art"));
        var manager = app.Manager();
        var source = Path.Combine(app.DataDir, "custom-icon.png");
        File.WriteAllBytes(source, Convert.FromBase64String(TestIconPngBase64));

        // Pick a rocket colour first; it should survive a custom icon round-trip.
        app.FindChild(manager, "IconColor_Green").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconColor == "#4CAF6D", what: "rocket colour saved");
        Assert.True(app.FindChild(manager, "IconColor_Teal").IsEnabled);

        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", source);
        app.WaitForConfig(c => !string.IsNullOrWhiteSpace(c.Collections[0].IconFile), what: "icon imported");
        app.WaitForIconPreviewStatus(manager, "Custom icon", "Manager preview to switch to the custom icon");

        var iconFile = app.ReadConfig().Collections[0].IconFile!;
        Assert.Equal("collection-" + app.ReadConfig().Collections[0].Id + ".png", iconFile);
        var storedPath = Path.Combine(app.DataDir, "icons", iconFile);
        Assert.True(File.Exists(storedPath));

        TestApp.WaitUntil(() => !app.FindChild(manager, "IconColor_Teal").IsEnabled, 4000, "rocket colours disabled for a custom icon");
        Assert.Contains("Custom icon in use", app.FindChild(manager, "IconColorNameText").Name);

        TestApp.WaitUntil(() => app.FindChild(manager, "BtnResetIcon").IsEnabled, 4000, "Reset icon enabled");
        app.FindChild(manager, "BtnResetIcon").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconFile is null, what: "icon reset");
        TestApp.WaitUntil(() => !File.Exists(storedPath), 4000, "custom icon file removed");
        Assert.False(app.FindChild(manager, "BtnResetIcon").IsEnabled);
        app.WaitForIconPreviewStatus(manager, "Rocket icon", "Manager preview to return to the rocket");
        Assert.Equal("#4CAF6D", app.ReadConfig().Collections[0].IconColor);
        TestApp.WaitUntil(() => app.FindChild(manager, "IconColor_Teal").IsEnabled, 4000, "rocket colours re-enabled after reset");
    }

    [Fact]
    public void IconLibrary_PicksAnIconFromShell32Dll_ThenResetReturnsToRocket()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Art"));
        var manager = app.Manager();

        // shell32.dll ships with Windows 11 and holds hundreds of icons.
        var library = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll");
        Assert.True(File.Exists(library), $"Expected {library} to exist.");

        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", library);

        TestApp.WaitUntil(
            () => app.TryFindChild(manager, "BtnIconPickerUse") is { IsEnabled: true },
            20000,
            "icon picker to populate from shell32.dll");
        Assert.Contains("shell32.dll", app.FindChild(manager, "IconPickerTitle").Name);
        Assert.Contains("icons found", app.FindChild(manager, "IconPickerMeta").Name);

        var libraryTiles = manager.FindAllDescendants(app.Cf.ByControlType(ControlType.Button))
            .Where(b => (b.Properties.AutomationId.ValueOrDefault ?? "").StartsWith("LibraryIcon_", StringComparison.Ordinal))
            .ToList();
        Assert.True(libraryTiles.Count >= 20, $"Expected many icons from shell32.dll, got {libraryTiles.Count}.");

        // Pick a specific icon (not the default first one) and apply it.
        app.FindChild(manager, "LibraryIcon_17").AsButton().Invoke();
        app.FindChild(manager, "BtnIconPickerUse").AsButton().Invoke();
        app.WaitForConfig(c => !string.IsNullOrWhiteSpace(c.Collections[0].IconFile), what: "library icon imported");
        app.WaitForIconPreviewStatus(manager, "Custom icon", "Manager preview to show the library icon");

        var collection = app.ReadConfig().Collections[0];
        Assert.Equal("collection-" + collection.Id + ".png", collection.IconFile);
        var storedPath = Path.Combine(app.DataDir, "icons", collection.IconFile!);
        Assert.True(File.Exists(storedPath));

        // Stored icon is a real PNG at a useful size.
        var png = File.ReadAllBytes(storedPath);
        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png[..8]);
        var width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        Assert.True(width >= 48 && height >= 48, $"Expected a large icon, got {width}x{height}.");

        TestApp.WaitUntil(() => !app.FindChild(manager, "IconColor_Teal").IsEnabled, 4000, "rocket colours disabled while library icon is used");

        app.FindChild(manager, "BtnResetIcon").AsButton().Invoke();
        app.WaitForConfig(c => c.Collections[0].IconFile is null, what: "library icon reset");
        app.WaitForIconPreviewStatus(manager, "Rocket icon", "Manager preview to return to the rocket");
        TestApp.WaitUntil(() => app.FindChild(manager, "IconColor_Teal").IsEnabled, 4000, "rocket colours re-enabled");
        Assert.False(File.Exists(storedPath));
    }

    [Fact]
    public void IconLibrary_CanExtractAnIconFromAnyProgramFile_NotOnlyShell32()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Tools"));
        var manager = app.Manager();

        // A completely different file from shell32.dll: LaunchR.exe's own application icon.
        var program = TestApp.AppExe;
        Assert.True(File.Exists(program), $"Expected {program} to exist.");

        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", program);

        // A one-icon file is applied directly; if the file exposes several icons, confirm the picker.
        TestApp.WaitUntil(
            () => !string.IsNullOrWhiteSpace(app.ReadConfig().Collections[0].IconFile) ||
                  app.TryFindChild(manager, "BtnIconPickerUse") is not null,
            10000,
            "icon extraction from an arbitrary EXE");
        if (app.TryFindChild(manager, "BtnIconPickerUse") is not null)
        {
            TestApp.WaitUntil(() => app.FindChild(manager, "BtnIconPickerUse").IsEnabled, 15000, "picker to populate");
            app.FindChild(manager, "BtnIconPickerUse").AsButton().Invoke();
        }

        app.WaitForConfig(c => !string.IsNullOrWhiteSpace(c.Collections[0].IconFile), what: "EXE icon saved");
        app.WaitForIconPreviewStatus(manager, "Custom icon", "Manager preview to show the EXE icon");
        var stored = Path.Combine(app.DataDir, "icons", app.ReadConfig().Collections[0].IconFile!);
        Assert.True(File.Exists(stored));
        var png = File.ReadAllBytes(stored);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png[..8]);
    }

    [Fact]
    public void ChoosingASecondLibraryIcon_ReplacesTheFirstWithoutRestart()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Art"));
        var manager = app.Manager();
        var library = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll");

        // First choice: icon 17.
        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", library);
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnIconPickerUse") is { IsEnabled: true }, 20000, "first picker");
        app.FindChild(manager, "LibraryIcon_17").AsButton().Invoke();
        app.FindChild(manager, "BtnIconPickerUse").AsButton().Invoke();
        app.WaitForConfig(c => !string.IsNullOrWhiteSpace(c.Collections[0].IconFile), what: "first library icon saved");
        app.WaitForIconPreviewStatus(manager, "Custom icon", "first library icon to be decoded for the preview");
        var storedPath = Path.Combine(app.DataDir, "icons", app.ReadConfig().Collections[0].IconFile!);
        TestApp.WaitUntil(() => File.Exists(storedPath), 4000, "first icon PNG written");
        var firstBytes = File.ReadAllBytes(storedPath);

        // Second choice in the same session: a different icon. Preview/taskbar must follow
        // immediately (no restart); the stored file must be replaced too.
        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", library);
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnIconPickerUse") is { IsEnabled: true }, 20000, "second picker");
        app.FindChild(manager, "LibraryIcon_4").AsButton().Invoke();
        app.FindChild(manager, "BtnIconPickerUse").AsButton().Invoke();

        TestApp.WaitUntil(
            () => File.Exists(storedPath) && !File.ReadAllBytes(storedPath).SequenceEqual(firstBytes),
            8000,
            "second icon to replace the first PNG");
        app.WaitForIconPreviewStatus(manager, "Custom icon", "second library icon to be decoded for the preview");
        Assert.Equal("collection-" + app.ReadConfig().Collections[0].Id + ".png", app.ReadConfig().Collections[0].IconFile);
        Assert.Contains("icon 4", app.FindChild(manager, "StatusText").Name);

        // The collection list/taskbar still use the same window, so no restart was needed.
        var button = app.TaskbarButton("SonusLucis.LaunchR.Collection." + app.ReadConfig().Collections[0].Id);
        Assert.StartsWith("Art", button.Name);
    }

    [Fact]
    public void AppDisplayName_IsEditableInline_AndControlsThePopupTileLabel()
    {
        var seed = TestData.ConfigWithCollections("Tools");
        const string longDefault = "A Very Long Default Application Name That Would Clip";
        seed.Collections[0].AddApp(longDefault, "https://example.com/very/long/path", id: "long-app");

        using var app = new TestApp(seed, new[] { "--manager" });
        var manager = app.Manager();

        // The inline box is disabled until an app is selected.
        Assert.False(app.FindChild(manager, "TxtAppDisplayName").IsEnabled);
        app.FindChild(manager, "AppsList").AsListBox().Items[0].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "TxtAppDisplayName").IsEnabled, 3000, "display-name box enabled");

        var nameBox = app.FindChild(manager, "TxtAppDisplayName");
        Assert.Equal(longDefault, nameBox.AsTextBox().Text);

        nameBox.Patterns.Value.Pattern.SetValue("Long Docs");
        nameBox.Focus();
        Thread.Sleep(120);
        Keyboard.Press(VirtualKeyShort.ENTER);
        app.WaitForConfig(c => c.Collections[0].Apps[0].Name == "Long Docs", what: "inline rename saved");
        TestApp.WaitUntil(
            () => app.FindChild(manager, "AppsList").AsListBox().Items[0].Name == "Long Docs",
            3000,
            "list row to show the custom name");

        // The popup tile label is the custom name, not the truncated default.
        var id = app.ReadConfig().Collections[0].Id;
        var aumid = "SonusLucis.LaunchR.Collection." + id;
        app.ClickTaskbarButton(aumid);
        var popup = app.WaitForPopupOpen("Tools");
        Assert.Equal("Long Docs", app.FindChild(popup, "AppTile_long-app").Name);
        Keyboard.Press(VirtualKeyShort.ESCAPE);
        app.WaitForPopupClosed("Tools");
        manager.SetForeground();

        // Clearing the inline name falls back to the default derived from the target.
        app.FindChild(manager, "AppsList").AsListBox().Items[0].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "TxtAppDisplayName").IsEnabled, 3000, "display-name box re-enabled");
        nameBox = app.FindChild(manager, "TxtAppDisplayName");
        nameBox.Patterns.Value.Pattern.SetValue("   ");
        nameBox.Focus();
        Thread.Sleep(120);
        Keyboard.Press(VirtualKeyShort.ENTER);
        app.WaitForConfig(c => c.Collections[0].Apps[0].Name == "example.com", what: "blank name falls back to the default");
    }

    [Fact]
    public void AppDisplayName_CanBeEditedInTheEditAppDialog()
    {
        var seed = TestData.ConfigWithCollections("Tools");
        seed.Collections[0].AddApp("Old Label", "https://example.com/", id: "app-1");

        using var app = new TestApp(seed, new[] { "--manager" });
        var manager = app.Manager();
        app.FindChild(manager, "AppsList").AsListBox().Items[0].Patterns.SelectionItem.Pattern.Select();
        TestApp.WaitUntil(() => app.FindChild(manager, "BtnEditApp").IsEnabled, 3000, "Edit enabled");
        app.FindChild(manager, "BtnEditApp").AsButton().Invoke();
        app.FindChild(manager, "TxtEditName").Patterns.Value.Pattern.SetValue("New Label");
        app.FindChild(manager, "BtnEditSave").AsButton().Invoke();

        app.WaitForConfig(c => c.Collections[0].Apps[0].Name == "New Label", what: "dialog rename saved");
        TestApp.WaitUntil(() => app.FindChild(manager, "AppsList").AsListBox().Items[0].Name == "New Label", 3000, "row updated");
        Assert.Equal("New Label", app.FindChild(manager, "TxtAppDisplayName").AsTextBox().Text);
    }

    [Fact]
    public void IconLibraryPicker_CancelLeavesTheExistingIconUnchanged()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Art"));
        var manager = app.Manager();
        var library = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll");

        app.FindChild(manager, "BtnChooseIcon").AsButton().Invoke();
        app.ChooseFile("Choose a collection icon", library);
        TestApp.WaitUntil(
            () => app.TryFindChild(manager, "BtnIconPickerUse") is { IsEnabled: true },
            20000,
            "icon picker to populate");

        app.FindChild(manager, "BtnIconPickerCancel").AsButton().Invoke();
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnIconPickerUse") is null, 4000, "icon picker to close");
        Assert.Null(app.ReadConfig().Collections[0].IconFile);
        var iconsDir = Path.Combine(app.DataDir, "icons");
        Assert.True(!Directory.Exists(iconsDir) || Directory.GetFiles(iconsDir).Length == 0);
    }

    [Fact]
    public void AboutDialog_ShowsVersionCreditsAndLicence_AndClosesWithEscOrButton()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();

        app.FindChild(manager, "BtnAbout").AsButton().Invoke();
        app.FindChild(manager, "BtnAboutClose");

        var productVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(TestApp.AppExe).ProductVersion;
        Assert.Equal($"Version {productVersion}", app.FindChild(manager, "AboutVersionText").Name);
        Assert.Equal("Sonus Lucis", app.FindChild(manager, "AboutDesignCredit").Name);
        Assert.Equal("Built with DeepSeek V4.1 Flash 1214 via Opencode", app.FindChild(manager, "AboutCodeCredit").Name);
        Assert.Contains("Sonus Lucis", app.FindChild(manager, "AboutArtCredit").Name);
        Assert.Contains("MIT", app.FindChild(manager, "AboutLicenceText").Name);
        Assert.Contains("2026", app.FindChild(manager, "AboutLicenceText").Name);
        Assert.Contains("Montserrat", app.FindChild(manager, "AboutTypefaceText").Name);
        Assert.Contains("github.com/sonuslucis-debug/launchr", app.FindChild(manager, "AboutSourceText").Name);

        // Sonus Lucis credits and the repository URL are active links (target URLs exposed via HelpText).
        var designLink = app.FindChild(manager, "AboutDesignLink");
        Assert.Equal(ControlType.Hyperlink, designLink.ControlType);
        Assert.Equal("Sonus Lucis", designLink.Name);
        Assert.Contains("https://sonuslucis.com", designLink.Properties.HelpText.ValueOrDefault);

        var artLink = app.FindChild(manager, "AboutArtLink");
        Assert.Equal(ControlType.Hyperlink, artLink.ControlType);
        Assert.Equal("Sonus Lucis", artLink.Name);
        Assert.Contains("https://sonuslucis.com", artLink.Properties.HelpText.ValueOrDefault);

        var sourceLink = app.FindChild(manager, "AboutSourceLink");
        Assert.Equal(ControlType.Hyperlink, sourceLink.ControlType);
        Assert.Equal("github.com/sonuslucis-debug/launchr", sourceLink.Name);
        Assert.Contains("https://github.com/sonuslucis-debug/launchr", sourceLink.Properties.HelpText.ValueOrDefault);

        // Esc closes it.
        Keyboard.Press(VirtualKeyShort.ESCAPE);
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnAboutClose") is null, 3000, "About dialog to close with Esc");

        // Enter also closes it.
        app.FindChild(manager, "BtnAbout").AsButton().Invoke();
        app.FindChild(manager, "BtnAboutClose");
        TestApp.WaitUntil(
            () =>
            {
                try
                {
                    return app.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault == "BtnAboutClose";
                }
                catch
                {
                    return false;
                }
            },
            3000,
            "Close button to receive focus");
        Keyboard.Press(VirtualKeyShort.ENTER);
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnAboutClose") is null, 3000, "About dialog to close with Enter");

        // Reopen and close it with the Close button.
        app.FindChild(manager, "BtnAbout").AsButton().Invoke();
        app.FindChild(manager, "BtnAboutClose").AsButton().Invoke();
        TestApp.WaitUntil(() => app.TryFindChild(manager, "BtnAboutClose") is null, 3000, "About dialog to close with the Close button");
    }

    [Fact]
    public void ThemeButtons_ApplyDarkLightAndSystemImmediately_AndPersist()
    {
        using var app = StartManager(TestData.ConfigWithCollections("Internet"));
        var manager = app.Manager();

        string EffectiveTheme() => app.FindChild(manager, "ThemeNameText").Properties.ItemStatus.ValueOrDefault ?? "";

        // Dark applies immediately and is saved.
        app.FindChild(manager, "ThemeDark").AsButton().Invoke();
        app.WaitForConfig(c => c.Settings.Theme == "dark", what: "dark theme preference saved");
        TestApp.WaitUntil(() => EffectiveTheme() == "dark", 4000, "dark theme applied");
        Assert.Contains("Dark", app.FindChild(manager, "ThemeNameText").Name);
        Assert.Contains("Theme set to Dark", app.FindChild(manager, "StatusText").Name);

        // Light applies immediately and is saved.
        app.FindChild(manager, "ThemeLight").AsButton().Invoke();
        app.WaitForConfig(c => c.Settings.Theme == "light", what: "light theme preference saved");
        TestApp.WaitUntil(() => EffectiveTheme() == "light", 4000, "light theme applied");
        Assert.Contains("Light", app.FindChild(manager, "ThemeNameText").Name);

        // System follows the Windows app theme again.
        app.FindChild(manager, "ThemeSystem").AsButton().Invoke();
        app.WaitForConfig(c => c.Settings.Theme == "system", what: "system theme preference saved");
        TestApp.WaitUntil(() => EffectiveTheme() is "light" or "dark", 4000, "system theme applied");
        Assert.Contains("System (follows Windows)", app.FindChild(manager, "ThemeNameText").Name);
    }

    [Fact]
    public void SavedDarkThemePreference_IsAppliedAtStartup()
    {
        var seed = TestData.ConfigWithCollections("Internet");
        seed.Settings.Theme = "dark";

        using var app = new TestApp(seed, new[] { "--manager" });
        var manager = app.Manager();

        var themeText = app.FindChild(manager, "ThemeNameText");
        Assert.Contains("Theme: Dark", themeText.Name);
        TestApp.WaitUntil(
            () => app.FindChild(manager, "ThemeNameText").Properties.ItemStatus.ValueOrDefault == "dark",
            4000,
            "saved dark theme to be applied at startup");
    }
}
