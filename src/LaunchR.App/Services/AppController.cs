using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using LaunchR.Core;
using LaunchR.Windows;

namespace LaunchR.Services;

/// <summary>Owns configuration, collection taskbar windows, the Manager window and overlays.</summary>
public sealed class AppController
{
    private readonly ConfigStore _store;
    private readonly IconStore _icons;
    private readonly IAppLauncher _launcher;
    private readonly ThemeService _theme;
    private readonly StartupOptions _options;
    private readonly Dictionary<string, CollectionWindow> _collectionWindows = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<YeahOverlayWindow> _overlays = new();
    private ManagerWindow? _manager;
    private bool _exiting;

    public AppController(
        ConfigStore store,
        IconStore icons,
        IAppLauncher launcher,
        StartupOptions options,
        ThemeService theme)
    {
        _store = store;
        _icons = icons;
        _launcher = launcher;
        _options = options;
        _theme = theme;
        LoadResult = _store.Load();
        Config = LoadResult.Config;
        AutoStart = new AutoStartManager(options.AutoStartKeyPath);
    }

    public LaunchRConfig Config { get; }

    public AutoStartManager AutoStart { get; }

    public ConfigLoadResult LoadResult { get; }

    public ConfigStore Store => _store;

    public IconStore Icons => _icons;

    public ThemeService Theme => _theme;

    public StartupOptions Options => _options;

    public bool IsExiting => _exiting;

    public string Version =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public void Start()
    {
        // Keep the optional startup command pointing at this executable (for example if it moved).
        if (Config.Settings.StartWithWindows)
        {
            try
            {
                AutoStart.Enable(ExecutablePath());
            }
            catch
            {
                // A startup-entry refresh failure must never block launching LaunchR.
            }
        }

        var firstRun = Config.Collections.Count == 0;
        if (firstRun)
        {
            Config.Collections.Add(ConfigHelpers.CreateCollection("My Apps"));
            TrySave(out _);
        }

        foreach (var collection in Config.Collections)
            CreateCollectionWindow(collection);

        _manager = new ManagerWindow(this);
        _manager.EnsureHandleForMessages();

        // Started by the Windows startup entry: put the collection taskbar buttons in place only.
        if (_options.SilentStart)
            return;

        if (firstRun || _options.StartWithManager)
        {
            _manager.ShowManager(Config.Collections[0].Id);
        }
        else if (_collectionWindows.TryGetValue(Config.Collections[0].Id, out var first))
        {
            first.OpenFromShellActivation();
        }
    }

    /// <summary>True when LaunchR's startup setting is on and its Run entry is present.</summary>
    public bool IsAutoStartEffective => Config.Settings.StartWithWindows && AutoStart.IsEnabled();

    /// <summary>
    /// Enables or disables the per-user Windows startup entry, then saves the setting. On failure
    /// the registry is left as close to the previous state as possible and the error is returned.
    /// </summary>
    public bool TrySetStartWithWindows(bool enabled, out string? error)
    {
        try
        {
            if (enabled)
                AutoStart.Enable(ExecutablePath());
            else
                AutoStart.Disable();
        }
        catch (Exception ex)
        {
            error = $"Could not update Windows startup: {ex.Message}";
            return false;
        }

        Config.Settings.StartWithWindows = enabled;
        if (!TrySave(out error))
            return false;

        error = null;
        return true;
    }

    /// <summary>
    /// Saves the in-app theme preference ("system", "light" or "dark") and applies it immediately.
    /// Any --theme pin for the current run is cleared when the user chooses a theme in the app.
    /// </summary>
    public bool TrySetTheme(string? mode, out string? error)
    {
        var normalized = ThemeModes.Normalize(mode);
        var previous = Config.Settings.Theme;
        Config.Settings.Theme = normalized;
        if (!TrySave(out error))
        {
            Config.Settings.Theme = previous;
            return false;
        }

        _theme.ForcedTheme = null;
        _theme.PreferredTheme = ThemeService.ToAppTheme(normalized);
        _theme.Apply(_theme.PreferredTheme ?? _theme.Detect());
        error = null;
        return true;
    }

    private static string ExecutablePath()
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(path))
            path = Process.GetCurrentProcess().MainModule?.FileName;
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Could not determine the LaunchR executable path.");
        return path;
    }

    public bool TrySave(out string? error)
    {
        try
        {
            _store.Save(Config);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = $"Could not save: {ex.Message}";
            return false;
        }
    }

    public void AddCollection(CollectionConfig collection) => CreateCollectionWindow(collection);

    public void DeleteCollection(CollectionConfig collection, out string? error)
    {
        Config.Collections.Remove(collection);
        _icons.RemoveIconsFor(collection.Id);
        if (_collectionWindows.Remove(collection.Id, out var window))
            window.CloseForReal();
        TrySave(out error);
    }

    public void NotifyCollectionUpdated(CollectionConfig collection)
    {
        if (_collectionWindows.TryGetValue(collection.Id, out var window))
            window.RefreshFromConfig();
    }

    public void OpenManager(string? collectionId = null)
    {
        foreach (var window in _collectionWindows.Values.ToList())
            window.ClosePopup();
        _manager?.ShowManager(collectionId);
    }

    /// <summary>Called when a second launch broadcasts the "show manager" message.</summary>
    public void HandleShowManagerMessage() => OpenManager();

    public LaunchOutcome LaunchApp(AppEntry entry) => _launcher.Launch(entry);

    public ImageSource GetCollectionIcon(CollectionConfig collection, int decodeWidth = 64) =>
        GetCollectionIcon(collection, decodeWidth, out _);

    /// <summary>
    /// Returns the collection's icon. <paramref name="isCustom"/> is true only when a custom icon
    /// file was found and decoded; otherwise the tinted default rocket is returned.
    /// </summary>
    public ImageSource GetCollectionIcon(CollectionConfig collection, int decodeWidth, out bool isCustom)
    {
        isCustom = false;
        var path = _icons.ResolveIconPath(collection);
        if (path is not null)
        {
            var loaded = ImageLoader.LoadFile(path, decodeWidth);
            if (loaded is not null)
            {
                isCustom = true;
                return loaded;
            }
        }

        try
        {
            // Default icon: the vector rocket from style/Launchr_icon.svg, tinted with the collection's icon colour.
            return RocketIconRenderer.Render(collection.IconColor, decodeWidth);
        }
        catch
        {
            return ImageLoader.DefaultRocket(decodeWidth);
        }
    }

    public ImageSource GetAppIcon(AppEntry entry, int size = 48)
    {
        if (TargetInfo.IsUrl(entry.Target))
            return ShellIconLoader.GetUrlIcon(size) ?? ImageLoader.DefaultRocket(size <= 32 ? 64 : 128);
        var shellIcon = ShellIconLoader.GetIcon(entry.Target, size);
        return shellIcon ?? ImageLoader.DefaultRocket(size <= 32 ? 64 : 128);
    }

    public void ShowYeah(int screenX, int screenY, Color accent)
    {
        if (_exiting)
            return;
        var overlay = new YeahOverlayWindow();
        _overlays.Add(overlay);
        overlay.Closed += (_, _) => _overlays.Remove(overlay);
        overlay.Play(screenX, screenY, accent);
        // Bubble-"pop" sound effect, played alongside the "Yeah!" animation.
        PopSoundPlayer.Play();
    }

    public void Exit()
    {
        if (_exiting)
            return;
        _exiting = true;

        foreach (var overlay in _overlays.ToList())
        {
            try
            {
                overlay.Close();
            }
            catch
            {
                // Ignore overlay shutdown errors.
            }
        }
        _overlays.Clear();

        foreach (var window in _collectionWindows.Values.ToList())
        {
            try
            {
                window.CloseForReal();
            }
            catch
            {
                // Ignore window shutdown errors.
            }
        }
        _collectionWindows.Clear();

        try
        {
            _manager?.CloseForReal();
        }
        catch
        {
            // Ignore manager shutdown errors.
        }

        Application.Current.Shutdown();
    }

    private void CreateCollectionWindow(CollectionConfig collection)
    {
        if (_collectionWindows.ContainsKey(collection.Id))
            return;
        var window = new CollectionWindow(collection, this);
        _collectionWindows[collection.Id] = window;
        window.ShowMinimized();
    }
}
