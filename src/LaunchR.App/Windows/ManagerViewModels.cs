using System.ComponentModel;
using System.Windows.Media;
using LaunchR.Core;

namespace LaunchR.Windows;

public sealed class CollectionRowVm
{
    public CollectionRowVm(CollectionConfig collection, ImageSource icon, Brush accentBrush, string accentName)
    {
        Collection = collection;
        Icon = icon;
        AccentBrush = accentBrush;
        AccentName = accentName;
    }

    public CollectionConfig Collection { get; }

    public string Name => Collection.Name;

    public string AppsSummary => Collection.Apps.Count == 1 ? "1 app" : $"{Collection.Apps.Count} apps";

    public ImageSource Icon { get; }

    public Brush AccentBrush { get; }

    public string AccentName { get; }

    public override string ToString() => Name;
}

public sealed class AppRowVm : INotifyPropertyChanged
{
    public AppRowVm(AppEntry entry, ImageSource icon, bool isMissing)
    {
        Entry = entry;
        Icon = icon;
        IsMissing = isMissing;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AppEntry Entry { get; }

    public string Name => Entry.Name;

    public string TargetDisplay =>
        string.IsNullOrWhiteSpace(Entry.Arguments) ? Entry.Target : $"{Entry.Target} {Entry.Arguments}";

    public ImageSource Icon { get; }

    public bool IsMissing { get; }

    /// <summary>Call after editing the entry's name/arguments in place so the row text updates.</summary>
    public void NotifyDisplayChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TargetDisplay)));
    }

    public override string ToString() => Name;
}
