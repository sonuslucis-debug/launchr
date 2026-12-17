using System.Windows;
using LaunchR.Core;
using Microsoft.Win32;

namespace LaunchR.Services;

public enum AppTheme
{
    Light,
    Dark,
}

/// <summary>Follows the Windows "app mode" light/dark setting and swaps the theme dictionary live.</summary>
public sealed class ThemeService : IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private bool _disposed;

    public ThemeService()
    {
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public AppTheme Current { get; private set; } = AppTheme.Dark;

    /// <summary>When set (via the --theme option), the theme is pinned for this run.</summary>
    public AppTheme? ForcedTheme { get; set; }

    /// <summary>Saved in-app theme preference: Light/Dark, or null to follow the OS.</summary>
    public AppTheme? PreferredTheme { get; set; }

    public event Action<AppTheme>? ThemeChanged;

    /// <summary>Maps settings.theme ("system"/"light"/"dark") to an app theme, or null for System.</summary>
    public static AppTheme? ToAppTheme(string? mode) => ThemeModes.Normalize(mode) switch
    {
        ThemeModes.Light => AppTheme.Light,
        ThemeModes.Dark => AppTheme.Dark,
        _ => null,
    };

    public AppTheme Detect()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            if (key?.GetValue("AppsUseLightTheme") is int value)
                return value != 0 ? AppTheme.Light : AppTheme.Dark;
        }
        catch
        {
            // Fall through to the default.
        }
        return AppTheme.Light;
    }

    public void Apply(AppTheme theme)
    {
        var app = Application.Current;
        if (app is null)
            return;

        Current = theme;
        var source = new Uri(theme == AppTheme.Dark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative);
        var dictionary = new ResourceDictionary { Source = source };
        var merged = app.Resources.MergedDictionaries;
        if (merged.Count > 0)
            merged[0] = dictionary;
        else
            merged.Add(dictionary);

        ThemeChanged?.Invoke(theme);
    }

    /// <summary>Re-reads the OS setting and applies it if it changed.</summary>
    public void Refresh()
    {
        var detected = ForcedTheme ?? PreferredTheme ?? Detect();
        if (detected != Current)
            Apply(detected);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color))
            return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted)
            return;
        dispatcher.BeginInvoke(Refresh);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }
}
