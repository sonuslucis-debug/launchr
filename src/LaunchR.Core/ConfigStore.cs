using System.Text.Json;
using System.Text.Json.Serialization;

namespace LaunchR.Core;

/// <summary>Loads and saves the single JSON configuration file with atomic writes and recovery.</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public ConfigStore(string dataDirectory)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory))
            throw new ArgumentException("A data directory is required.", nameof(dataDirectory));
        DataDirectory = Path.GetFullPath(dataDirectory);
    }

    public string DataDirectory { get; }

    public string ConfigPath => Path.Combine(DataDirectory, "collections.json");

    public string BackupPath => Path.Combine(DataDirectory, "collections.bak.json");

    public string IconsDirectory => Path.Combine(DataDirectory, "icons");

    public LaunchRConfig NewConfig() => new();

    /// <summary>
    /// Loads the configuration. A missing file yields an empty configuration.
    /// A damaged file is backed up and, when possible, the previous backup is restored.
    /// </summary>
    public ConfigLoadResult Load()
    {
        Directory.CreateDirectory(DataDirectory);

        if (!File.Exists(ConfigPath))
            return new ConfigLoadResult(NewConfig(), false, null);

        try
        {
            var config = Deserialize(File.ReadAllText(ConfigPath));
            ConfigHelpers.Normalize(config);
            return new ConfigLoadResult(config, false, null);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidDataException or IOException)
        {
            var backupPath = Path.Combine(
                DataDirectory,
                $"collections.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json");

            try
            {
                File.Move(ConfigPath, backupPath, overwrite: true);
            }
            catch
            {
                backupPath = null;
            }

            if (File.Exists(BackupPath))
            {
                try
                {
                    var restored = Deserialize(File.ReadAllText(BackupPath));
                    ConfigHelpers.Normalize(restored);
                    return new ConfigLoadResult(
                        restored,
                        true,
                        "collections.json could not be read. The last backup was restored.",
                        backupPath);
                }
                catch
                {
                    // Fall through to a fresh configuration.
                }
            }

            return new ConfigLoadResult(
                NewConfig(),
                true,
                backupPath is null
                    ? "collections.json could not be read. LaunchR started with a fresh configuration."
                    : $"collections.json could not be read. A copy was saved as {Path.GetFileName(backupPath)} and LaunchR started with a fresh configuration.",
                backupPath);
        }
    }

    /// <summary>Writes the configuration atomically, keeping the previous good copy as a backup.</summary>
    public void Save(LaunchRConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        ConfigHelpers.Normalize(config);
        Directory.CreateDirectory(DataDirectory);

        var json = JsonSerializer.Serialize(config, JsonOptions);
        var tempPath = ConfigPath + ".tmp";
        File.WriteAllText(tempPath, json);

        if (File.Exists(ConfigPath))
        {
            try
            {
                File.Copy(ConfigPath, BackupPath, overwrite: true);
            }
            catch
            {
                // A failed backup must not block saving the new configuration.
            }
        }

        File.Move(tempPath, ConfigPath, overwrite: true);
    }

    private static LaunchRConfig Deserialize(string json)
    {
        var config = JsonSerializer.Deserialize<LaunchRConfig>(json, JsonOptions)
                     ?? throw new InvalidDataException("The configuration file was empty.");
        return config;
    }
}
