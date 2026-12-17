using System.Windows;
using LaunchR.Core;
using LaunchR.Services;

namespace LaunchR;

public partial class App : Application
{
    private ThemeService? _theme;
    private SingleInstance? _instance;

    public static new App Current => (App)Application.Current;

    public AppController? Controller { get; private set; }

    public ThemeService? Theme => _theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = StartupOptions.Parse(e.Args);
        _instance = SingleInstance.Acquire(options.DataDirectory);
        if (!_instance.IsOwner)
        {
            // Another LaunchR owns this data directory: ask it to surface the Manager window.
            _instance.SignalExistingInstance();
            Shutdown(0);
            return;
        }

        _theme = new ThemeService();
        // --theme pins the theme for this run (handy for screenshots and tests).
        _theme.ForcedTheme = options.ThemeOverride switch
        {
            "dark" => AppTheme.Dark,
            "light" => AppTheme.Light,
            _ => null,
        };

        var store = new ConfigStore(options.DataDirectory);
        var icons = new IconStore(store.IconsDirectory);
        var launcher = new ShellAppLauncher();

        Controller = new AppController(store, icons, launcher, options, _theme);
        // The in-app preference (Settings → Theme) applies unless --theme pinned one for this run.
        _theme.PreferredTheme = ThemeService.ToAppTheme(Controller.Config.Settings.Theme);
        _theme.Apply(_theme.ForcedTheme ?? _theme.PreferredTheme ?? _theme.Detect());
        Controller.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _theme?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
