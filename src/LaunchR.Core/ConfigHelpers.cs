namespace LaunchR.Core;

public static class ConfigHelpers
{
    public static CollectionConfig CreateCollection(string name, string? id = null) => new()
    {
        Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id,
        Name = string.IsNullOrWhiteSpace(name) ? "New Collection" : name.Trim(),
        Apps = new List<AppEntry>(),
    };

    /// <summary>Returns <paramref name="baseName"/> or "baseName 2", "baseName 3", … if taken.</summary>
    public static string UniqueCollectionName(IEnumerable<CollectionConfig> existing, string baseName, string? ignoreId = null)
    {
        var name = string.IsNullOrWhiteSpace(baseName) ? "New Collection" : baseName.Trim();
        var taken = new HashSet<string>(
            existing.Where(c => !string.Equals(c.Id, ignoreId, StringComparison.OrdinalIgnoreCase)).Select(c => c.Name.Trim()),
            StringComparer.OrdinalIgnoreCase);

        if (!taken.Contains(name))
            return name;

        for (var i = 2; i < 10_000; i++)
        {
            var candidate = $"{name} {i}";
            if (!taken.Contains(candidate))
                return candidate;
        }
        return name;
    }

    public static bool ContainsTarget(CollectionConfig collection, string? target)
    {
        var key = TargetInfo.NormalizeTargetKey(target);
        if (key.Length == 0)
            return false;
        return collection.Apps.Any(a => TargetInfo.NormalizeTargetKey(a.Target) == key);
    }

    /// <summary>Adds a new entry derived from <paramref name="target"/>. Returns false if it is a duplicate.</summary>
    public static bool AddFromTarget(CollectionConfig collection, string target, out AppEntry? added, string? name = null)
    {
        added = null;
        var trimmed = (target ?? "").Trim().Trim('"');
        if (trimmed.Length == 0)
            return false;
        if (ContainsTarget(collection, trimmed))
            return false;

        added = new AppEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = string.IsNullOrWhiteSpace(name) ? TargetInfo.DeriveName(trimmed) : name.Trim(),
            Target = trimmed,
            Arguments = "",
        };
        collection.Apps.Add(added);
        return true;
    }

    /// <summary>Moves an item by <paramref name="delta"/> positions (-1 = up, +1 = down).</summary>
    public static bool Move<T>(IList<T> list, int index, int delta)
    {
        var target = index + delta;
        if (index < 0 || index >= list.Count || target < 0 || target >= list.Count || delta == 0)
            return false;
        (list[index], list[target]) = (list[target], list[index]);
        return true;
    }

    /// <summary>Fills in missing or invalid fields after loading from disk.</summary>
    public static void Normalize(LaunchRConfig? config)
    {
        if (config is null)
            return;

        config.Version = 1;
        config.Settings ??= new LaunchRSettings();
        config.Settings.Theme = ThemeModes.Normalize(config.Settings.Theme);
        config.Collections ??= new List<CollectionConfig>();
        config.Collections.RemoveAll(c => c is null);

        var seenCollectionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var collection in config.Collections)
        {
            if (string.IsNullOrWhiteSpace(collection.Id) || !seenCollectionIds.Add(collection.Id.Trim()))
            {
                collection.Id = Guid.NewGuid().ToString("N");
                seenCollectionIds.Add(collection.Id);
            }
            else
            {
                collection.Id = collection.Id.Trim();
            }

            collection.Name = string.IsNullOrWhiteSpace(collection.Name) ? "Untitled Collection" : collection.Name.Trim();
            collection.AccentColor = AccentPalette.NormalizeColor(collection.AccentColor);
            collection.IconColor = AccentPalette.NormalizeColor(collection.IconColor);
            if (string.IsNullOrWhiteSpace(collection.IconFile))
            {
                collection.IconFile = null;
            }
            else
            {
                var safe = Path.GetFileName(collection.IconFile.Trim());
                collection.IconFile = string.IsNullOrWhiteSpace(safe) ? null : safe;
            }

            collection.Apps ??= new List<AppEntry>();
            collection.Apps.RemoveAll(a => a is null);
            var seenAppIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var app in collection.Apps)
            {
                if (string.IsNullOrWhiteSpace(app.Id) || !seenAppIds.Add(app.Id.Trim()))
                {
                    app.Id = Guid.NewGuid().ToString("N");
                    seenAppIds.Add(app.Id);
                }
                else
                {
                    app.Id = app.Id.Trim();
                }

                app.Target = (app.Target ?? "").Trim();
                app.Arguments = (app.Arguments ?? "").Trim();
                app.Name = string.IsNullOrWhiteSpace(app.Name)
                    ? TargetInfo.DeriveName(app.Target)
                    : app.Name.Trim();
            }
        }
    }
}
