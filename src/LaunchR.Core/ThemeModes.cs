namespace LaunchR.Core;

/// <summary>In-app theme preference values stored in settings.theme.</summary>
public static class ThemeModes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static IReadOnlyList<string> All { get; } = new[] { System, Light, Dark };

    /// <summary>Returns a valid preference ("system", "light" or "dark"); anything else becomes "system".</summary>
    public static string Normalize(string? mode) => mode?.Trim().ToLowerInvariant() switch
    {
        Light => Light,
        Dark => Dark,
        _ => System,
    };
}
