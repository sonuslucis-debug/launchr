using System.Text.Json;

namespace LaunchR.Core.Tests;

public class ConfigStoreTests
{
    [Fact]
    public void Load_MissingFile_ReturnsEmptyConfig()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);

        var result = store.Load();

        Assert.False(result.Recovered);
        Assert.Null(result.Message);
        Assert.Empty(result.Config.Collections);
        Assert.True(result.Config.Settings.ShowYeah);
        Assert.False(File.Exists(store.ConfigPath));
    }

    [Fact]
    public void SaveAndLoad_RoundTripsEverything()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        var config = new LaunchRConfig
        {
            Settings = new LaunchRSettings { ShowYeah = false, StartWithWindows = true, Theme = "dark" },
            Collections =
            {
                new CollectionConfig
                {
                    Id = "work",
                    Name = "Work",
                    AccentColor = "#2AA79B",
                    IconColor = "#e0685a",
                    IconFile = "collection-work.png",
                    Apps =
                    {
                        new AppEntry { Id = "a1", Name = "Editor", Target = @"C:\Apps\Editor.exe", Arguments = "--safe" },
                        new AppEntry { Id = "a2", Name = "Docs", Target = "https://example.com/docs" },
                    },
                },
            },
        };

        store.Save(config);
        var loaded = store.Load();

        Assert.False(loaded.Recovered);
        Assert.False(loaded.Config.Settings.ShowYeah);
        Assert.True(loaded.Config.Settings.StartWithWindows);
        Assert.Equal("dark", loaded.Config.Settings.Theme);
        var work = Assert.Single(loaded.Config.Collections);
        Assert.Equal("work", work.Id);
        Assert.Equal("Work", work.Name);
        Assert.Equal("#2AA79B", work.AccentColor);
        Assert.Equal("#E0685A", work.IconColor);
        Assert.Equal("collection-work.png", work.IconFile);
        Assert.Collection(work.Apps,
            a => { Assert.Equal("Editor", a.Name); Assert.Equal("--safe", a.Arguments); },
            a => { Assert.Equal("Docs", a.Name); Assert.Equal("https://example.com/docs", a.Target); });
    }

    [Fact]
    public void Save_UsesCamelCaseJsonAndWritesNoTempFile()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        store.Save(new LaunchRConfig
        {
            Collections = { new CollectionConfig { Name = "Internet", Apps = { new AppEntry { Name = "Browser", Target = "https://example.com" } } } },
        });

        var json = File.ReadAllText(store.ConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.True(root.TryGetProperty("collections", out var collections));
        Assert.True(root.TryGetProperty("settings", out var settings));
        Assert.True(settings.TryGetProperty("showYeah", out _));
        Assert.False(settings.GetProperty("startWithWindows").GetBoolean());
        Assert.Equal("system", settings.GetProperty("theme").GetString());
        var first = collections[0];
        Assert.False(first.TryGetProperty("accentColor", out _)); // null values are omitted
        Assert.Equal("Browser", first.GetProperty("apps")[0].GetProperty("name").GetString());
        Assert.True(first.GetProperty("apps")[0].TryGetProperty("arguments", out _));
        Assert.False(File.Exists(store.ConfigPath + ".tmp"));
    }

    [Fact]
    public void Save_KeepsPreviousGoodCopyAsBackup()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        store.Save(new LaunchRConfig { Collections = { new CollectionConfig { Name = "First" } } });
        store.Save(new LaunchRConfig { Collections = { new CollectionConfig { Name = "Second" } } });

        Assert.True(File.Exists(store.BackupPath));
        Assert.Contains("First", File.ReadAllText(store.BackupPath));
        Assert.Contains("Second", File.ReadAllText(store.ConfigPath));
    }

    [Fact]
    public void Load_CorruptJson_BacksUpFileAndStartsFresh()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(store.ConfigPath, "{ this is not json !!");

        var result = store.Load();

        Assert.True(result.Recovered);
        Assert.NotNull(result.Message);
        Assert.Empty(result.Config.Collections);
        Assert.NotNull(result.CorruptBackupPath);
        Assert.True(File.Exists(result.CorruptBackupPath));
        Assert.False(File.Exists(store.ConfigPath));
    }

    [Fact]
    public void Load_CorruptJson_RestoresLastBackupWhenAvailable()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        store.Save(new LaunchRConfig { Collections = { new CollectionConfig { Name = "Good One" } } });
        store.Save(new LaunchRConfig { Collections = { new CollectionConfig { Name = "Latest Good" } } });
        File.WriteAllText(store.ConfigPath, "null");

        var result = store.Load();

        Assert.True(result.Recovered);
        Assert.Contains("backup", result.Message, StringComparison.OrdinalIgnoreCase);
        var restored = Assert.Single(result.Config.Collections);
        Assert.Equal("Good One", restored.Name);
        Assert.NotNull(result.CorruptBackupPath);
        Assert.True(File.Exists(result.CorruptBackupPath));
    }

    [Fact]
    public void Load_NormalizesMissingAndInvalidFields()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(store.ConfigPath, """
        {
          "collections": [
            { "id": "", "name": "  ", "accentColor": "red", "iconColor": "blue", "iconFile": "..\\..\\evil.png",
              "apps": [ { "id": "", "name": "", "target": "  https://www.example.com/path  ", "arguments": "  -x  " } ] },
            { "id": "dup", "name": "One", "iconColor": "#2aa79b", "apps": null },
            { "id": "dup", "name": "Two", "apps": [ null, { "id": "x", "name": "Doc", "target": "C:\\a.txt" } ] }
          ],
          "settings": null
        }
        """);

        var result = store.Load();

        Assert.False(result.Recovered);
        var cfg = result.Config;
        Assert.NotNull(cfg.Settings);
        Assert.True(cfg.Settings.ShowYeah);
        Assert.False(cfg.Settings.StartWithWindows); // old configs without the field default to off
        Assert.Equal("system", cfg.Settings.Theme);  // missing/invalid theme falls back to following Windows
        Assert.Equal(3, cfg.Collections.Count);

        var first = cfg.Collections[0];
        Assert.False(string.IsNullOrWhiteSpace(first.Id));
        Assert.Equal("Untitled Collection", first.Name);
        Assert.Null(first.AccentColor);
        Assert.Null(first.IconColor);
        Assert.Equal("evil.png", first.IconFile);
        Assert.Equal("#2AA79B", cfg.Collections[1].IconColor);
        var app = Assert.Single(first.Apps);
        Assert.False(string.IsNullOrWhiteSpace(app.Id));
        Assert.Equal("example.com", app.Name);
        Assert.Equal("https://www.example.com/path", app.Target);
        Assert.Equal("-x", app.Arguments);

        Assert.NotEqual("dup", cfg.Collections[0].Id); // first got a fresh id
        Assert.Equal("dup", cfg.Collections[1].Id);    // second keeps the first claim on the id
        Assert.NotEqual(cfg.Collections[1].Id, cfg.Collections[2].Id); // third duplicate got a fresh id
        Assert.False(string.IsNullOrWhiteSpace(cfg.Collections[2].Id));
        Assert.NotNull(cfg.Collections[1].Apps);
        Assert.Single(cfg.Collections[2].Apps);
        Assert.Equal("Doc", cfg.Collections[2].Apps[0].Name);
    }

    [Fact]
    public void Load_HandlesEmptyFileAsCorrupt()
    {
        using var temp = new TempDir();
        var store = new ConfigStore(temp.Path);
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(store.ConfigPath, "");

        var result = store.Load();

        Assert.True(result.Recovered);
        Assert.Empty(result.Config.Collections);
    }
}
