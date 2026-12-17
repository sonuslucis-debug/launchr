using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LaunchR.Core;
using LaunchR.Services;
using Microsoft.Win32;

namespace LaunchR.Windows;

/// <summary>Manager window: curate collections, apps, icons, accent colours and settings.</summary>
public partial class ManagerWindow : Window
{
    private enum StatusKind
    {
        Info,
        Success,
        Error,
        Warning,
    }

    private readonly AppController _controller;
    private IntPtr _hwnd;
    private bool _suppress;
    private bool _allowClose;
    private bool _dialogOpen;
    private CollectionConfig? _selectedCollection;
    private AppEntry? _selectedApp;
    private AppEntry? _editingApp;
    private CollectionConfig? _confirmingDelete;

    public ManagerWindow(AppController controller)
    {
        InitializeComponent();
        _controller = controller;
        _controller.Theme.ThemeChanged += OnThemeChanged;
        HeaderLogo.Source = ImageLoader.DefaultRocket(64);
        UpdateFooter();
        RefreshAll(selectCollectionId: null, selectAppId: null);

        if (_controller.LoadResult.Recovered && !string.IsNullOrWhiteSpace(_controller.LoadResult.Message))
            ShowStatus(_controller.LoadResult.Message, StatusKind.Warning);
    }

    /// <summary>Creates the window handle without showing the window (for single-instance messages).</summary>
    public void EnsureHandleForMessages()
    {
        new WindowInteropHelper(this).EnsureHandle();
    }

    public void ShowManager(string? collectionId = null)
    {
        if (!IsVisible)
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Show();
        }
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        RefreshAll(collectionId ?? _selectedCollection?.Id, _selectedApp?.Id);
        Activate();
        Focus();
    }

    public void CloseForReal()
    {
        _allowClose = true;
        Close();
    }

    // ------------------------------------------------------------------
    // Window plumbing
    // ------------------------------------------------------------------

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        WindowIdentity.SetAppUserModelId(_hwnd, WindowIdentity.ManagerAppId, "LaunchR");
        ApplyDwm();
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
    }

    private void ApplyDwm()
    {
        if (_hwnd != IntPtr.Zero)
            DwmHelper.Apply(_hwnd, _controller.Theme.Current == AppTheme.Dark, roundCorners: false);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x001A && lParam != IntPtr.Zero)
        {
            var area = Marshal.PtrToStringUni(lParam);
            if (string.Equals(area, "ImmersiveColorSet", StringComparison.Ordinal))
                _controller.Theme.Refresh();
        }
        else if (SingleInstance.ShowManagerMessage != 0 && msg == SingleInstance.ShowManagerMessage)
        {
            handled = true;
            Dispatcher.BeginInvoke(new Action(() => _controller.HandleShowManagerMessage()));
        }
        return IntPtr.Zero;
    }

    private void OnThemeChanged(AppTheme theme)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            ApplyDwm();
            RefreshAll(_selectedCollection?.Id, _selectedApp?.Id);
        }));
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
            return;
        // Closing the Manager keeps LaunchR running in the taskbar.
        e.Cancel = true;
        if (_dialogOpen)
            CloseDialog();
        Hide();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _controller.Theme.ThemeChanged -= OnThemeChanged;
        if (_hwnd != IntPtr.Zero)
            HwndSource.FromHwnd(_hwnd)?.RemoveHook(WndProc);
    }

    private void OnExit(object sender, RoutedEventArgs e)
    {
        CloseDialog();
        _controller.Exit();
    }

    // ------------------------------------------------------------------
    // Refreshing
    // ------------------------------------------------------------------

    private void RefreshAll(string? selectCollectionId, string? selectAppId)
    {
        _suppress = true;
        try
        {
            ChkShowYeah.IsChecked = _controller.Config.Settings.ShowYeah;

            var themeAccent = TryBrush("AccentBrightBrush", Brushes.DodgerBlue);
            var rows = new List<CollectionRowVm>();
            foreach (var collection in _controller.Config.Collections)
            {
                var option = AccentPalette.FindByHex(collection.AccentColor);
                var accentBrush = option.Hex is null
                    ? themeAccent
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString(option.Hex));
                rows.Add(new CollectionRowVm(
                    collection,
                    _controller.GetCollectionIcon(collection, 64),
                    accentBrush,
                    option.Name));
            }

            CollectionsList.ItemsSource = rows;
            CollectionsMeta.Text = rows.Count == 1 ? "1 COLLECTION" : $"{rows.Count} COLLECTIONS";

            CollectionConfig? collectionToSelect = null;
            if (!string.IsNullOrEmpty(selectCollectionId))
                collectionToSelect = _controller.Config.Collections.FirstOrDefault(c => c.Id == selectCollectionId);
            if (collectionToSelect is null && _selectedCollection is not null)
                collectionToSelect = _controller.Config.Collections.FirstOrDefault(c => c.Id == _selectedCollection.Id);
            collectionToSelect ??= _controller.Config.Collections.FirstOrDefault();
            _selectedCollection = collectionToSelect;

            if (collectionToSelect is not null)
            {
                var row = rows.First(r => ReferenceEquals(r.Collection, collectionToSelect));
                CollectionsList.SelectedItem = row;
                CollectionsList.ScrollIntoView(row);
            }
        }
        finally
        {
            _suppress = false;
        }

        RefreshDetail(selectAppId);
        UpdateFooter();
    }

    private void RefreshDetail(string? selectAppId)
    {
        _suppress = true;
        try
        {
            var collection = _selectedCollection;
            if (collection is null)
            {
                TxtCollectionName.Text = "";
                TxtCollectionName.IsEnabled = false;
                IconPreview.Source = null;
                AccentPanel.Children.Clear();
                AccentNameText.Text = "";
                AppsList.ItemsSource = null;
                AppsEmptyText.Visibility = Visibility.Collapsed;
                AppsMeta.Text = "0 APPS";
                _selectedApp = null;
                return;
            }

            TxtCollectionName.IsEnabled = true;
            TxtCollectionName.Text = collection.Name;
            IconPreview.Source = _controller.GetCollectionIcon(collection, 128);
            BuildAccentSwatches(collection);

            var appRows = new List<AppRowVm>();
            foreach (var app in collection.Apps)
            {
                appRows.Add(new AppRowVm(
                    app,
                    _controller.GetAppIcon(app, 32),
                    !TargetInfo.TargetExists(app.Target)));
            }

            AppsList.ItemsSource = appRows;
            AppsEmptyText.Visibility = collection.Apps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            AppsMeta.Text = collection.Apps.Count == 1 ? "1 APP" : $"{collection.Apps.Count} APPS";

            AppEntry? appToSelect = null;
            if (!string.IsNullOrEmpty(selectAppId))
                appToSelect = collection.Apps.FirstOrDefault(a => a.Id == selectAppId);
            if (appToSelect is null && _selectedApp is not null)
                appToSelect = collection.Apps.FirstOrDefault(a => a.Id == _selectedApp.Id);
            _selectedApp = appToSelect;

            if (appToSelect is not null)
            {
                var row = appRows.First(r => ReferenceEquals(r.Entry, appToSelect));
                AppsList.SelectedItem = row;
                AppsList.ScrollIntoView(row);
            }
        }
        finally
        {
            _suppress = false;
        }

        UpdateCommandStates();
    }

    private void BuildAccentSwatches(CollectionConfig collection)
    {
        AccentPanel.Children.Clear();
        var current = AccentPalette.NormalizeColor(collection.AccentColor);
        var themeAccent = TryBrush("AccentBrightBrush", Brushes.DodgerBlue);
        var normalBorder = TryBrush("BorderBrush", Brushes.Gray);
        var selectedBorder = TryBrush("TextBrush", Brushes.White);
        var style = (Style)FindResource("BtnSwatch");

        foreach (var option in AccentPalette.All)
        {
            var isSelected = string.Equals(option.Hex, current, StringComparison.OrdinalIgnoreCase);
            var brush = option.Hex is null
                ? themeAccent
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString(option.Hex));
            var button = new Button
            {
                Style = style,
                Background = brush,
                Tag = option,
                BorderBrush = isSelected ? selectedBorder : normalBorder,
                BorderThickness = new Thickness(isSelected ? 2 : 1),
                ToolTip = isSelected ? $"{option.Name} (selected)" : option.Name,
            };
            AutomationProperties.SetAutomationId(button, "Accent_" + option.Name);
            AutomationProperties.SetName(button, option.Name);
            button.Click += OnAccentClick;
            AccentPanel.Children.Add(button);
        }

        var selected = AccentPalette.FindByHex(current);
        AccentNameText.Text = selected.Hex is null
            ? "Accent: Default (follows the OS theme)"
            : $"Accent: {selected.Name}";
    }

    private void UpdateCommandStates()
    {
        var collection = _selectedCollection;
        var collectionIndex = collection is not null ? _controller.Config.Collections.IndexOf(collection) : -1;
        var hasCollection = collection is not null;

        BtnNewCollection.IsEnabled = true;
        BtnNewCollectionHeader.IsEnabled = true;
        BtnDeleteCollection.IsEnabled = hasCollection;
        BtnMoveCollectionUp.IsEnabled = hasCollection && collectionIndex > 0;
        BtnMoveCollectionDown.IsEnabled = hasCollection && collectionIndex >= 0 &&
                                          collectionIndex < _controller.Config.Collections.Count - 1;

        var app = _selectedApp;
        var appIndex = collection is not null && app is not null ? collection.Apps.IndexOf(app) : -1;
        BtnAddApps.IsEnabled = hasCollection;
        BtnChooseIcon.IsEnabled = hasCollection;
        BtnResetIcon.IsEnabled = hasCollection && !string.IsNullOrWhiteSpace(collection!.IconFile);
        BtnEditApp.IsEnabled = hasCollection && app is not null;
        BtnRemoveApp.IsEnabled = hasCollection && app is not null;
        BtnMoveAppUp.IsEnabled = hasCollection && app is not null && appIndex > 0;
        BtnMoveAppDown.IsEnabled = hasCollection && app is not null && appIndex >= 0 && appIndex < collection!.Apps.Count - 1;
    }

    private void UpdateFooter()
    {
        var collections = _controller.Config.Collections.Count;
        var apps = _controller.Config.Collections.Sum(c => c.Apps.Count);
        FooterInfo.Text = $"v{_controller.Version}  ·  {collections} {(collections == 1 ? "collection" : "collections")}  ·  " +
                          $"{apps} {(apps == 1 ? "app" : "apps")}  ·  Starts on demand";
        FooterInfo.ToolTip = $"Data folder: {_controller.Store.DataDirectory}";
    }

    private Brush TryBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private void ShowStatus(string message, StatusKind kind = StatusKind.Info)
    {
        StatusText.Text = message;
        StatusText.ToolTip = message;
        StatusText.Foreground = kind switch
        {
            StatusKind.Success => TryBrush("SuccessBrush", Brushes.MediumSeaGreen),
            StatusKind.Error => TryBrush("DangerBrush", Brushes.IndianRed),
            StatusKind.Warning => TryBrush("WarningBrush", Brushes.Goldenrod),
            _ => TryBrush("TextMutedBrush", Brushes.Gray),
        };
    }

    private bool SaveChanges(string successMessage)
    {
        if (!_controller.TrySave(out var error))
        {
            ShowStatus(error ?? "Could not save the configuration.", StatusKind.Error);
            return false;
        }
        ShowStatus(successMessage, StatusKind.Success);
        UpdateFooter();
        return true;
    }

    // ------------------------------------------------------------------
    // Collections
    // ------------------------------------------------------------------

    private void OnCollectionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
            return;
        if (CollectionsList.SelectedItem is CollectionRowVm row)
        {
            _selectedCollection = row.Collection;
            _selectedApp = null;
            RefreshDetail(null);
        }
    }

    private void OnNewCollection(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen)
            return;
        var name = ConfigHelpers.UniqueCollectionName(_controller.Config.Collections, "New Collection");
        var collection = ConfigHelpers.CreateCollection(name);
        _controller.Config.Collections.Add(collection);
        SaveChanges($"Created collection '{name}'.");
        _controller.AddCollection(collection);
        RefreshAll(collection.Id, null);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            TxtCollectionName.Focus();
            TxtCollectionName.SelectAll();
            Keyboard.Focus(TxtCollectionName);
        }));
    }

    private void OnDeleteCollection(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _selectedCollection is null)
            return;
        _confirmingDelete = _selectedCollection;
        ConfirmTitle.Text = "Delete collection";
        ConfirmMessage.Text = _confirmingDelete.Apps.Count == 0
            ? $"Delete \"{_confirmingDelete.Name}\"? This cannot be undone."
            : $"Delete \"{_confirmingDelete.Name}\" and its {_confirmingDelete.Apps.Count} " +
              $"{(_confirmingDelete.Apps.Count == 1 ? "app entry" : "app entries")}? The apps themselves are not uninstalled.";
        ShowDialog(ConfirmDialog);
    }

    private void OnConfirmCancel(object sender, RoutedEventArgs e)
    {
        _confirmingDelete = null;
        CloseDialog();
    }

    private void OnConfirmDelete(object sender, RoutedEventArgs e)
    {
        var collection = _confirmingDelete;
        _confirmingDelete = null;
        CloseDialog();
        if (collection is null)
            return;

        var index = _controller.Config.Collections.IndexOf(collection);
        var name = collection.Name;
        _controller.DeleteCollection(collection, out var error);
        _selectedCollection = null;
        _selectedApp = null;

        if (error is not null)
            ShowStatus(error, StatusKind.Error);
        else
            ShowStatus($"Deleted collection '{name}'.", StatusKind.Success);

        string? nextId = null;
        if (_controller.Config.Collections.Count > 0)
            nextId = _controller.Config.Collections[Math.Clamp(index, 0, _controller.Config.Collections.Count - 1)].Id;

        RefreshAll(nextId, null);
    }

    private void OnMoveCollectionUp(object sender, RoutedEventArgs e) => MoveCollection(-1);

    private void OnMoveCollectionDown(object sender, RoutedEventArgs e) => MoveCollection(1);

    private void MoveCollection(int delta)
    {
        var collection = _selectedCollection;
        if (collection is null)
            return;
        var list = _controller.Config.Collections;
        if (!ConfigHelpers.Move(list, list.IndexOf(collection), delta))
            return;
        SaveChanges($"Moved '{collection.Name}' {(delta < 0 ? "up" : "down")}.");
        RefreshAll(collection.Id, _selectedApp?.Id);
    }

    private void OnNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CommitName();
            AppsList.Focus();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            TxtCollectionName.Text = _selectedCollection?.Name ?? "";
            AppsList.Focus();
        }
    }

    private void OnNameLostFocus(object sender, RoutedEventArgs e)
    {
        CommitName();
    }

    private void CommitName()
    {
        if (_suppress || _selectedCollection is null)
            return;
        var collection = _selectedCollection;
        var raw = TxtCollectionName.Text.Trim();
        var newName = raw.Length == 0 ? "Untitled Collection" : raw;
        newName = ConfigHelpers.UniqueCollectionName(_controller.Config.Collections, newName, ignoreId: collection.Id);
        if (string.Equals(newName, collection.Name, StringComparison.Ordinal))
        {
            TxtCollectionName.Text = collection.Name;
            return;
        }

        var oldName = collection.Name;
        collection.Name = newName;
        TxtCollectionName.Text = newName;
        if (SaveChanges($"Renamed '{oldName}' to '{newName}'."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, _selectedApp?.Id);
    }

    // ------------------------------------------------------------------
    // Collection appearance
    // ------------------------------------------------------------------

    private void OnAccentClick(object sender, RoutedEventArgs e)
    {
        if (_suppress || _selectedCollection is null)
            return;
        if (sender is not Button { Tag: AccentOption option } button)
            return;
        var collection = _selectedCollection;
        var current = AccentPalette.NormalizeColor(collection.AccentColor);
        if (string.Equals(option.Hex, current, StringComparison.OrdinalIgnoreCase))
            return;

        collection.AccentColor = option.Hex;
        if (SaveChanges(option.Hex is null
                ? "Accent colour reset to the OS theme default."
                : $"Accent colour set to {option.Name}."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, _selectedApp?.Id);
    }

    private void OnChooseIcon(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _selectedCollection is null)
            return;
        var collection = _selectedCollection;
        var dialog = new OpenFileDialog
        {
            Title = "Choose a collection icon",
            Filter = "Icon images (*.png;*.ico;*.jpg;*.jpeg;*.bmp)|*.png;*.ico;*.jpg;*.jpeg;*.bmp|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            var stored = _controller.Icons.ImportIcon(collection.Id, dialog.FileName);
            collection.IconFile = stored;
            if (SaveChanges($"Updated the icon for '{collection.Name}'."))
                _controller.NotifyCollectionUpdated(collection);
            RefreshAll(collection.Id, _selectedApp?.Id);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, StatusKind.Error);
        }
    }

    private void OnResetIcon(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _selectedCollection is null)
            return;
        var collection = _selectedCollection;
        if (string.IsNullOrWhiteSpace(collection.IconFile))
            return;
        collection.IconFile = null;
        _controller.Icons.RemoveIconsFor(collection.Id);
        if (SaveChanges($"Reset the icon for '{collection.Name}' to the LaunchR rocket."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, _selectedApp?.Id);
    }

    // ------------------------------------------------------------------
    // Apps
    // ------------------------------------------------------------------

    private void OnAddApps(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _selectedCollection is null)
            return;
        var dialog = new OpenFileDialog
        {
            Title = "Add apps to collection",
            Filter = "Apps and shortcuts (*.exe;*.lnk;*.bat;*.cmd;*.com;*.msc)|*.exe;*.lnk;*.bat;*.cmd;*.com;*.msc|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = true,
        };
        if (dialog.ShowDialog(this) != true)
            return;
        AddTargets(dialog.FileNames);
    }

    private void AddTargets(IEnumerable<string> targets)
    {
        if (_selectedCollection is null)
            return;
        var collection = _selectedCollection;
        var added = 0;
        var duplicates = 0;

        foreach (var target in targets)
        {
            var trimmed = (target ?? "").Trim();
            if (trimmed.Length == 0)
                continue;
            if (ConfigHelpers.AddFromTarget(collection, trimmed, out _))
                added++;
            else
                duplicates++;
        }

        if (added == 0 && duplicates == 0)
            return;

        if (added > 0)
        {
            if (SaveChanges(added == 1 ? "Added 1 app." : $"Added {added} apps."))
                _controller.NotifyCollectionUpdated(collection);
        }

        if (duplicates > 0)
        {
            var duplicateMessage = duplicates == 1
                ? "1 item was already in this collection."
                : $"{duplicates} items were already in this collection.";
            if (added == 0)
                ShowStatus(duplicateMessage, StatusKind.Warning);
            else
                ShowStatus($"{added} added. {duplicateMessage}", StatusKind.Success);
        }

        RefreshAll(collection.Id, _selectedApp?.Id);
    }

    private void OnAppSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
            return;
        _selectedApp = (AppsList.SelectedItem as AppRowVm)?.Entry;
        UpdateCommandStates();
    }

    private void OnRemoveApp(object sender, RoutedEventArgs e)
    {
        if (_selectedCollection is null || _selectedApp is null)
            return;
        var collection = _selectedCollection;
        var app = _selectedApp;
        var index = collection.Apps.IndexOf(app);
        if (index < 0)
            return;

        collection.Apps.RemoveAt(index);
        string? nextId = collection.Apps.Count > 0
            ? collection.Apps[Math.Clamp(index, 0, collection.Apps.Count - 1)].Id
            : null;
        _selectedApp = null;
        if (SaveChanges($"Removed '{app.Name}' from '{collection.Name}'."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, nextId);
    }

    private void OnMoveAppUp(object sender, RoutedEventArgs e) => MoveApp(-1);

    private void OnMoveAppDown(object sender, RoutedEventArgs e) => MoveApp(1);

    private void MoveApp(int delta)
    {
        if (_selectedCollection is null || _selectedApp is null)
            return;
        var collection = _selectedCollection;
        var app = _selectedApp;
        if (!ConfigHelpers.Move(collection.Apps, collection.Apps.IndexOf(app), delta))
            return;
        if (SaveChanges($"Moved '{app.Name}' {(delta < 0 ? "up" : "down")}."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, app.Id);
    }

    private void OnEditApp(object sender, RoutedEventArgs e)
    {
        if (_dialogOpen || _selectedCollection is null || _selectedApp is null)
            return;
        _editingApp = _selectedApp;
        TxtEditName.Text = _editingApp.Name;
        TxtEditTarget.Text = _editingApp.Target;
        TxtEditArgs.Text = _editingApp.Arguments;
        EditError.Visibility = Visibility.Collapsed;
        EditError.Text = "";
        ShowDialog(EditDialog);
    }

    private void OnEditBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a target",
            Filter = "Programs, shortcuts and scripts (*.exe;*.lnk;*.bat;*.cmd;*.com;*.msc)|*.exe;*.lnk;*.bat;*.cmd;*.com;*.msc|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };
        if (dialog.ShowDialog(this) != true)
            return;
        TxtEditTarget.Text = dialog.FileName;
        if (string.IsNullOrWhiteSpace(TxtEditName.Text))
            TxtEditName.Text = TargetInfo.DeriveName(dialog.FileName);
    }

    private void OnEditCancel(object sender, RoutedEventArgs e)
    {
        _editingApp = null;
        CloseDialog();
    }

    private void OnEditSave(object sender, RoutedEventArgs e)
    {
        if (_selectedCollection is null || _editingApp is null)
        {
            CloseDialog();
            return;
        }

        var collection = _selectedCollection;
        var app = _editingApp;
        var name = TxtEditName.Text.Trim();
        var target = TxtEditTarget.Text.Trim().Trim('"');
        var arguments = TxtEditArgs.Text.Trim();

        if (target.Length == 0)
        {
            ShowEditError("Enter a target: a program, shortcut, document or URL.");
            return;
        }

        var key = TargetInfo.NormalizeTargetKey(target);
        if (collection.Apps.Any(other => !ReferenceEquals(other, app) &&
                                         TargetInfo.NormalizeTargetKey(other.Target) == key))
        {
            ShowEditError("Another app in this collection already uses that target.");
            return;
        }

        app.Name = name.Length == 0 ? TargetInfo.DeriveName(target) : name;
        app.Target = target;
        app.Arguments = arguments;
        _editingApp = null;
        CloseDialog();
        if (SaveChanges($"Updated '{app.Name}'."))
            _controller.NotifyCollectionUpdated(collection);
        RefreshAll(collection.Id, app.Id);
    }

    private void ShowEditError(string message)
    {
        EditError.Text = message;
        EditError.Visibility = Visibility.Visible;
    }

    // ------------------------------------------------------------------
    // Settings
    // ------------------------------------------------------------------

    private void OnShowYeahChanged(object sender, RoutedEventArgs e)
    {
        if (_suppress)
            return;
        _controller.Config.Settings.ShowYeah = ChkShowYeah.IsChecked == true;
        SaveChanges(_controller.Config.Settings.ShowYeah
            ? "'Yeah!' animation enabled."
            : "'Yeah!' animation disabled.");
    }

    // ------------------------------------------------------------------
    // Dialog helpers
    // ------------------------------------------------------------------

    private void ShowDialog(Border dialog)
    {
        _dialogOpen = true;
        DialogLayer.Visibility = Visibility.Visible;
        ConfirmDialog.Visibility = dialog == ConfirmDialog ? Visibility.Visible : Visibility.Collapsed;
        EditDialog.Visibility = dialog == EditDialog ? Visibility.Visible : Visibility.Collapsed;

        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (dialog == ConfirmDialog)
            {
                BtnConfirmCancel.Focus();
                Keyboard.Focus(BtnConfirmCancel);
            }
            else if (dialog == EditDialog)
            {
                TxtEditName.Focus();
                TxtEditName.SelectAll();
                Keyboard.Focus(TxtEditName);
            }
        }));
    }

    private void CloseDialog()
    {
        _dialogOpen = false;
        DialogLayer.Visibility = Visibility.Collapsed;
        ConfirmDialog.Visibility = Visibility.Collapsed;
        EditDialog.Visibility = Visibility.Collapsed;
        EditError.Visibility = Visibility.Collapsed;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ConfirmDialog.Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                _confirmingDelete = null;
                CloseDialog();
            }
            return;
        }

        if (EditDialog.Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                _editingApp = null;
                CloseDialog();
            }
            else if (e.Key == Key.Enter && Keyboard.FocusedElement is TextBox)
            {
                e.Handled = true;
                OnEditSave(sender, e);
            }
        }
    }

    // ------------------------------------------------------------------
    // Drag and drop
    // ------------------------------------------------------------------

    private void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        if (_dialogOpen)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        if (e.Data.GetDataPresent(DataFormats.FileDrop) || GetDroppedUrls(e.Data).Count > 0)
        {
            e.Effects = DragDropEffects.Copy;
            SetDropHighlight(true);
        }
        else
        {
            e.Effects = DragDropEffects.None;
            SetDropHighlight(false);
        }
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        SetDropHighlight(false);
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        SetDropHighlight(false);
        if (_dialogOpen || _selectedCollection is null)
            return;

        var targets = new List<string>();
        try
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                targets.AddRange(files);
        }
        catch
        {
            // Ignore malformed drop payloads.
        }
        targets.AddRange(GetDroppedUrls(e.Data));
        if (targets.Count > 0)
            AddTargets(targets);
        e.Handled = true;
    }

    private static List<string> GetDroppedUrls(IDataObject data)
    {
        var urls = new List<string>();
        try
        {
            if (data.GetDataPresent(DataFormats.UnicodeText) &&
                data.GetData(DataFormats.UnicodeText) is string text &&
                !string.IsNullOrWhiteSpace(text))
            {
                foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var trimmed = line.Trim();
                    if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        urls.Add(trimmed);
                }
            }
        }
        catch
        {
            // Ignore text formats that cannot be read.
        }
        return urls;
    }

    private void SetDropHighlight(bool active)
    {
        DropZone.Background = active
            ? TryBrush("AccentSoftBrush", Brushes.Transparent)
            : TryBrush("DropzoneBgBrush", Brushes.Transparent);
        DropZoneOutline.Stroke = active
            ? TryBrush("AccentBrightBrush", Brushes.DodgerBlue)
            : TryBrush("BorderBrush", Brushes.Gray);
    }
}
