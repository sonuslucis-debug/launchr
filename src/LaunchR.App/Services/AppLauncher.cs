using System.Diagnostics;
using System.IO;
using LaunchR.Core;

namespace LaunchR.Services;

public sealed record LaunchOutcome(bool Success, string? ErrorMessage);

public interface IAppLauncher
{
    LaunchOutcome Launch(AppEntry entry);
}

/// <summary>Launches entries through the Windows shell (exe, lnk, scripts, documents, URLs).</summary>
public sealed class ShellAppLauncher : IAppLauncher
{
    public LaunchOutcome Launch(AppEntry entry)
    {
        var target = (entry.Target ?? "").Trim();
        if (target.Length == 0)
            return new LaunchOutcome(false, "No target is set for this app.");

        if (!TargetInfo.TargetExists(target))
            return new LaunchOutcome(false, $"Target not found: {TargetInfo.Expand(target)}");

        var fileName = TargetInfo.IsUrl(target) ? target : TargetInfo.Expand(target);
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = true,
            };
            if (!string.IsNullOrWhiteSpace(entry.Arguments))
                startInfo.Arguments = entry.Arguments.Trim();
            if (!TargetInfo.IsUrl(target))
            {
                var directory = Path.GetDirectoryName(fileName);
                if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
                    startInfo.WorkingDirectory = directory;
            }

            Process.Start(startInfo);
            return new LaunchOutcome(true, null);
        }
        catch (Exception ex)
        {
            return new LaunchOutcome(false, $"Could not launch \"{entry.Name}\": {ex.Message}");
        }
    }
}
