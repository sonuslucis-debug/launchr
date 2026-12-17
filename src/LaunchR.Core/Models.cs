namespace LaunchR.Core;

/// <summary>One launchable entry inside a collection.</summary>
public sealed class AppEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "";

    /// <summary>Absolute file path, shortcut path, or URL.</summary>
    public string Target { get; set; } = "";

    /// <summary>Optional command-line arguments passed when launching.</summary>
    public string Arguments { get; set; } = "";
}

/// <summary>A named group of apps represented by one taskbar button.</summary>
public sealed class CollectionConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "";

    /// <summary>File name (not a path) inside the icons directory, or null for the default rocket.</summary>
    public string? IconFile { get; set; }

    /// <summary>Optional colour for the default rocket icon as "#RRGGBB", or null for the designed default.</summary>
    public string? IconColor { get; set; }

    /// <summary>Optional accent colour as "#RRGGBB", or null for the theme default.</summary>
    public string? AccentColor { get; set; }

    public List<AppEntry> Apps { get; set; } = new();
}

public sealed class LaunchRSettings
{
    /// <summary>Show the floating "Yeah!" graphic when an app is launched.</summary>
    public bool ShowYeah { get; set; } = true;

    /// <summary>Start LaunchR quietly when Windows starts (off by default).</summary>
    public bool StartWithWindows { get; set; } = false;

    /// <summary>Theme preference: "system" (follow Windows), "light" or "dark".</summary>
    public string Theme { get; set; } = ThemeModes.System;
}

public sealed class LaunchRConfig
{
    public int Version { get; set; } = 1;

    public List<CollectionConfig> Collections { get; set; } = new();

    public LaunchRSettings Settings { get; set; } = new();
}

/// <summary>Outcome of loading collections.json.</summary>
public sealed record ConfigLoadResult(
    LaunchRConfig Config,
    bool Recovered,
    string? Message,
    string? CorruptBackupPath = null);
