namespace LaunchR.Core;

/// <summary>Colour options for the default LaunchR rocket icon (from style/Launchr_icon.svg).</summary>
public static class RocketColors
{
    /// <summary>The designed rocket fill colour in Launchr_icon.svg.</summary>
    public const string DefaultHex = "#C7D4EF";

    /// <summary>Returns the effective "#RRGGBB" for a rocket colour setting (null/invalid falls back to the default).</summary>
    public static string Resolve(string? hex) => AccentPalette.NormalizeColor(hex) ?? DefaultHex;
}
