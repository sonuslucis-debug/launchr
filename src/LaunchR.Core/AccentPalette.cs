using System.Text.RegularExpressions;

namespace LaunchR.Core;

/// <summary>A selectable collection accent colour. A null hex means "use the theme default".</summary>
public sealed record AccentOption(string Name, string? Hex);

public static partial class AccentPalette
{
    public static IReadOnlyList<AccentOption> All { get; } = new[]
    {
        new AccentOption("Default", null),
        new AccentOption("Sky", "#3B9EEA"),
        new AccentOption("Teal", "#2AA79B"),
        new AccentOption("Green", "#4CAF6D"),
        new AccentOption("Amber", "#E0A23B"),
        new AccentOption("Coral", "#E0685A"),
        new AccentOption("Magenta", "#D45BA6"),
        new AccentOption("Violet", "#8B7BE8"),
    };

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexPattern();

    public static bool IsValidColor(string? hex) =>
        !string.IsNullOrWhiteSpace(hex) && HexPattern().IsMatch(hex.Trim());

    /// <summary>Returns an uppercase "#RRGGBB" when valid, otherwise null (theme default).</summary>
    public static string? NormalizeColor(string? hex) =>
        IsValidColor(hex) ? hex!.Trim().ToUpperInvariant() : null;

    public static AccentOption FindByHex(string? hex)
    {
        var normalized = NormalizeColor(hex);
        if (normalized is null)
            return All[0];
        foreach (var option in All)
        {
            if (string.Equals(option.Hex, normalized, StringComparison.OrdinalIgnoreCase))
                return option;
        }
        return new AccentOption("Custom", normalized);
    }
}
