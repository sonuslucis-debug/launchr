using System.Runtime.Versioning;
using Microsoft.Win32;

namespace LaunchR.Core;

/// <summary>
/// Manages LaunchR's optional per-user Windows startup entry under
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Toggling it requires no administrator rights.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class AutoStartManager
{
    public const string DefaultRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string DefaultValueName = "LaunchR";

    /// <summary>Argument written into the startup command so a login launch stays quiet.</summary>
    public const string SilentStartArgument = "--silent";

    private readonly string _runKeyPath;
    private readonly string _valueName;

    public AutoStartManager(string? runKeyPath = null, string? valueName = null)
    {
        _runKeyPath = string.IsNullOrWhiteSpace(runKeyPath) ? DefaultRunKeyPath : runKeyPath.Trim();
        _valueName = string.IsNullOrWhiteSpace(valueName) ? DefaultValueName : valueName.Trim();
    }

    public string RunKeyPath => _runKeyPath;

    public string ValueName => _valueName;

    /// <summary>Builds the Run value: the quoted executable path followed by extra arguments.</summary>
    public static string BuildCommand(string executablePath, string? arguments = SilentStartArgument)
    {
        var path = (executablePath ?? "").Trim().Trim('"');
        if (path.Length == 0)
            throw new ArgumentException("An executable path is required.", nameof(executablePath));

        var args = (arguments ?? "").Trim();
        return args.Length == 0 ? $"\"{path}\"" : $"\"{path}\" {args}";
    }

    /// <summary>Returns the registered startup command, or null when LaunchR has no startup entry.</summary>
    public string? GetCommand()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(_runKeyPath, writable: false);
            return key?.GetValue(_valueName) as string is { Length: > 0 } command ? command : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>True when the startup value exists in the Run key.</summary>
    public bool IsEnabled() => GetCommand() is not null;

    /// <summary>Creates or updates the startup value so Windows launches the given executable quietly.</summary>
    public void Enable(string executablePath, string? arguments = SilentStartArgument)
    {
        var command = BuildCommand(executablePath, arguments);
        using var key = Registry.CurrentUser.CreateSubKey(_runKeyPath, writable: true)
                        ?? throw new InvalidOperationException("Could not open the Windows startup registry key.");
        key.SetValue(_valueName, command, RegistryValueKind.String);
    }

    /// <summary>Removes LaunchR's startup value. Safe to call when no entry exists.</summary>
    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_runKeyPath, writable: true);
        key?.DeleteValue(_valueName, throwOnMissingValue: false);
    }

    /// <summary>Extracts the executable path from a startup command such as "\"C:\Apps\LaunchR.exe\" --silent".</summary>
    public static string? GetExecutablePath(string? command)
    {
        var value = (command ?? "").Trim();
        if (value.Length == 0)
            return null;
        if (value[0] == '"')
        {
            var end = value.IndexOf('"', 1);
            return end > 1 ? value.Substring(1, end - 1) : null;
        }
        var space = value.IndexOf(' ');
        return space < 0 ? value : value.Substring(0, space);
    }
}
