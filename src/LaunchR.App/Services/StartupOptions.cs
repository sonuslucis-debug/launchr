using System.IO;

namespace LaunchR.Services;

/// <summary>Command-line options.</summary>
public sealed class StartupOptions
{
    public string DataDirectory { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LaunchR");

    /// <summary>Show the Manager window on start instead of the first collection popup.</summary>
    public bool StartWithManager { get; init; }

    /// <summary>Optional theme override ("dark" or "light"); null follows the Windows app theme.</summary>
    public string? ThemeOverride { get; init; }

    public static StartupOptions Parse(string[]? args)
    {
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LaunchR");
        var manager = false;
        string? themeOverride = null;

        if (args is not null)
        {
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.Equals("--manager", StringComparison.OrdinalIgnoreCase))
                {
                    manager = true;
                }
                else if (arg.Equals("--data-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    dataDirectory = args[++i];
                }
                else if (arg.StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    dataDirectory = arg.Substring("--data-dir=".Length);
                }
                else if (arg.Equals("--theme", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    themeOverride = args[++i];
                }
                else if (arg.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase))
                {
                    themeOverride = arg.Substring("--theme=".Length);
                }
            }
        }

        if (string.IsNullOrWhiteSpace(dataDirectory))
            dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LaunchR");

        try
        {
            dataDirectory = Path.GetFullPath(dataDirectory);
        }
        catch
        {
            dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LaunchR");
        }

        if (themeOverride is not null &&
            !themeOverride.Equals("dark", StringComparison.OrdinalIgnoreCase) &&
            !themeOverride.Equals("light", StringComparison.OrdinalIgnoreCase))
            themeOverride = null;

        return new StartupOptions
        {
            DataDirectory = dataDirectory,
            StartWithManager = manager,
            ThemeOverride = themeOverride?.ToLowerInvariant(),
        };
    }
}
