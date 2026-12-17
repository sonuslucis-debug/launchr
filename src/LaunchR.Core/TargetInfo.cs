namespace LaunchR.Core;

/// <summary>Helpers for interpreting an app entry's target (file path, shortcut, or URL).</summary>
public static class TargetInfo
{
    private static readonly HashSet<string> UrlSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http", "https", "mailto", "ftp", "ftps", "ms-settings", "ms-windows-store", "shell",
    };

    public static bool IsUrl(string? target)
    {
        var value = target?.Trim();
        if (string.IsNullOrEmpty(value))
            return false;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return false;
        return !uri.IsFile && UrlSchemes.Contains(uri.Scheme);
    }

    public static string Expand(string? target) =>
        Environment.ExpandEnvironmentVariables((target ?? "").Trim());

    public static bool TargetExists(string? target)
    {
        var value = target?.Trim();
        if (string.IsNullOrEmpty(value))
            return false;
        if (IsUrl(value))
            return true;
        var expanded = Expand(value);
        return File.Exists(expanded) || Directory.Exists(expanded);
    }

    /// <summary>A friendly default name for a target path or URL.</summary>
    public static string DeriveName(string? target)
    {
        var value = target?.Trim() ?? "";
        if (value.Length == 0)
            return "New App";

        if (IsUrl(value))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
                return value;

            if (uri.Scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase))
            {
                var address = value.Substring("mailto:".Length).Split('?')[0];
                return string.IsNullOrWhiteSpace(address) ? value : address;
            }

            if ((uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                 uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
                 uri.Scheme.Equals("ftp", StringComparison.OrdinalIgnoreCase) ||
                 uri.Scheme.Equals("ftps", StringComparison.OrdinalIgnoreCase)) &&
                !string.IsNullOrWhiteSpace(uri.Host))
            {
                var host = uri.Host;
                return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && host.Length > 4
                    ? host.Substring(4)
                    : host;
            }

            if (uri.Scheme.Equals("shell", StringComparison.OrdinalIgnoreCase))
            {
                var trimmed = uri.OriginalString.TrimEnd('\\', '/');
                var cut = trimmed.LastIndexOfAny(new[] { '\\', ':', '/' });
                var tail = cut >= 0 && cut < trimmed.Length - 1 ? trimmed.Substring(cut + 1) : trimmed;
                return string.IsNullOrWhiteSpace(tail) ? value : tail;
            }

            return value;
        }

        var expanded = Expand(value);
        var fileName = Path.GetFileNameWithoutExtension(expanded);
        return string.IsNullOrWhiteSpace(fileName) ? expanded : fileName;
    }

    /// <summary>Key used to detect duplicate targets in a collection.</summary>
    public static string NormalizeTargetKey(string? target)
    {
        var value = target?.Trim() ?? "";
        if (value.Length == 0)
            return "";
        if (IsUrl(value))
            return value.TrimEnd('/').ToLowerInvariant();
        var expanded = Expand(value);
        try
        {
            expanded = Path.GetFullPath(expanded);
        }
        catch
        {
            // Keep the expanded value if it is not a valid path.
        }
        return expanded.TrimEnd('\\', '/').ToLowerInvariant();
    }
}
