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

namespace LaunchR.Windows;

/// <summary>
/// One collection's taskbar button and popup. The window stays minimized (keeping its taskbar
/// button alive) until the OS restores it from a taskbar click, at which point it becomes the popup.
/// </summary>
public partial class CollectionWindow : Window
{
    private const double HeaderHeight = 38;
    private const double ContentMargin = 6;
    private const double TileExtentX = 88; // 84 wide + 2 px margin each side
    private const double TileExtentY = 94; // 90 high + 2 px margin each side
    private const double ErrorHeight = 36;
    private const double MaxVisibleRows = 5;
    private const double ScrollbarAllowance = 18;
    private const double BorderAllowance = 2;
    private const double EmptyWidth = 320;
    private const double EmptyHeight = 38 + 104;

    private const int GwlStyle = -16;
    private const int WsSysMenu = 0x00080000;
    private const int WsMinimizeBox = 0x00020000;
    private const int WsMaximizeBox = 0x00010000;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    private readonly AppController _controller;
    private readonly CollectionConfig _config;
    private readonly List<Button> _tiles = new();

    private IntPtr _hwnd;
    private bool _ready;
    private bool _allowClose;
    private bool _isOpen;
    private bool _closingByCode;
    private bool _errorVisible;
    private int _columns = 1;
    private double _widthDip = EmptyWidth;
    private double _heightDip = EmptyHeight;
    private PixelRect? _lastButtonRect;
    private Color _accentColor = Color.FromRgb(0x4A, 0x9A, 0xD4);

    public CollectionWindow(CollectionConfig config, AppController controller)
    {
        InitializeComponent();
        _config = config;
        _controller = controller;
        _controller.Theme.ThemeChanged += OnThemeChanged;
        RefreshFromConfig();
    }

    public string CollectionId => _config.Id;

    public bool IsPopupOpen => _isOpen;

    /// <summary>Shows the window minimized so only its taskbar button is visible.</summary>
    public void ShowMinimized()
    {
        ShowActivated = false;
        Show();
        WindowState = WindowState.Minimized;
        _ready = true;
    }

    /// <summary>Opens the popup for the first launch of the app (no taskbar click involved).</summary>
    public void OpenFromShellActivation()
    {
        if (!_ready)
            return;
        WindowState = WindowState.Normal;
        Activate();
        // Normally OnStateChanged opens the popup; also ensure it opens even if the window had not
        // finished its initial minimise when this was called.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (!_isOpen && WindowState == WindowState.Normal && _ready)
                OpenPopupCore();
        }));
    }

    /// <summary>Re-reads the collection configuration: title, icon, accent, tiles.</summary>
    public void RefreshFromConfig()
    {
        Title = $"{_config.Name} — LaunchR";
        if (_hwnd != IntPtr.Zero)
        {
            // Keep the taskbar button's friendly name in sync when the collection is renamed.
            WindowIdentity.SetAppUserModelId(_hwnd, WindowIdentity.CollectionAppId(_config.Id), _config.Name);
        }
        try
        {
            Icon = _controller.GetCollectionIcon(_config, 64, out _);
        }
        catch
        {
            // Keep the previous icon if loading fails.
        }

        TitleText.Text = _config.Name.ToUpperInvariant();
        ApplyAccent();
        RebuildTiles();
    }

    public void ClosePopup()
    {
        if (!_isOpen && WindowState == WindowState.Minimized)
            return;
        _isOpen = false;
        _errorVisible = false;
        if (WindowState == WindowState.Normal)
        {
            _closingByCode = true;
            try
            {
                WindowState = WindowState.Minimized;
            }
            finally
            {
                _closingByCode = false;
            }
        }
    }

    public void CloseForReal()
    {
        _allowClose = true;
        Close();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        WindowIdentity.SetAppUserModelId(_hwnd, WindowIdentity.CollectionAppId(_config.Id), _config.Name);
        ApplyDwm();
        EnableTaskbarToggle();
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
    }

    /// <summary>
    /// A borderless popup window normally lacks WS_MINIMIZEBOX, which stops Windows from
    /// minimizing it when its own taskbar button is clicked again. Adding the style bit (with no
    /// visible caption, since WindowStyle is None) makes taskbar clicks toggle the popup closed.
    /// </summary>
    private void EnableTaskbarToggle()
    {
        if (_hwnd == IntPtr.Zero)
            return;
        var style = GetWindowLong(_hwnd, GwlStyle);
        style |= WsSysMenu | WsMinimizeBox;
        style &= ~WsMaximizeBox;
        SetWindowLong(_hwnd, GwlStyle, style);
        SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
            SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x001A && lParam != IntPtr.Zero)
        {
            var area = Marshal.PtrToStringUni(lParam);
            if (string.Equals(area, "ImmersiveColorSet", StringComparison.Ordinal))
                _controller.Theme.Refresh();
        }
        return IntPtr.Zero;
    }

    private void ApplyDwm()
    {
        if (_hwnd != IntPtr.Zero)
            DwmHelper.Apply(_hwnd, _controller.Theme.Current == AppTheme.Dark, roundCorners: true);
    }

    private void OnThemeChanged(AppTheme theme)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            ApplyDwm();
            ApplyAccent();
            if (_isOpen)
            {
                RebuildTiles();
                ComputeLayout();
                ApplyPlacement();
            }
        }));
    }

    private void ApplyAccent()
    {
        var app = Application.Current;
        var normalized = AccentPalette.NormalizeColor(_config.AccentColor);
        if (normalized is not null)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(normalized);
                _accentColor = color;
                RootBorder.Resources["TileAccentBrush"] = new SolidColorBrush(color);
                RootBorder.Resources["TileSoftBrush"] = new SolidColorBrush(Color.FromArgb(0x2E, color.R, color.G, color.B));
                RootBorder.Resources["TileLineBrush"] = new SolidColorBrush(Color.FromArgb(0xA6, color.R, color.G, color.B));
                RootBorder.Resources["SelectionBarBrush"] = new SolidColorBrush(color);
                RootBorder.Resources["FocusBrush"] = new SolidColorBrush(color);
                return;
            }
            catch
            {
                // Fall back to the theme accent below.
            }
        }

        RootBorder.Resources["TileAccentBrush"] = app.TryFindResource("AccentBrightBrush") as Brush ?? Brushes.DodgerBlue;
        RootBorder.Resources["TileSoftBrush"] = app.TryFindResource("AccentSoftBrush") as Brush ?? Brushes.Transparent;
        RootBorder.Resources["TileLineBrush"] = app.TryFindResource("AccentLineBrush") as Brush ?? Brushes.DodgerBlue;
        RootBorder.Resources["SelectionBarBrush"] = app.TryFindResource("SelectionBarBrush") as Brush ?? Brushes.DodgerBlue;
        RootBorder.Resources["FocusBrush"] = app.TryFindResource("FocusBrush") as Brush ?? Brushes.DodgerBlue;
        _accentColor = (app.TryFindResource("AccentBrightBrush") as SolidColorBrush)?.Color ?? Color.FromRgb(0x4A, 0x9A, 0xD4);
    }

    private void RebuildTiles()
    {
        AppsPanel.Children.Clear();
        _tiles.Clear();

        foreach (var entry in _config.Apps)
        {
            var tile = CreateTile(entry);
            AppsPanel.Children.Add(tile);
            _tiles.Add(tile);
        }

        EmptyPanel.Visibility = _config.Apps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        AppsScroll.Visibility = _config.Apps.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private Button CreateTile(AppEntry entry)
    {
        var missing = !TargetInfo.TargetExists(entry.Target);
        var iconSource = _controller.GetAppIcon(entry, 48);

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var iconHost = new Grid
        {
            Width = 48,
            Height = 48,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var image = new Image
        {
            Source = iconSource,
            Width = 48,
            Height = 48,
            Stretch = Stretch.Uniform,
            Opacity = missing ? 0.4 : 1.0,
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        iconHost.Children.Add(image);

        if (missing)
        {
            var badge = new Border
            {
                Width = 15,
                Height = 15,
                CornerRadius = new CornerRadius(7.5),
                Background = TryBrush("DangerBrush", Brushes.IndianRed),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = "!",
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, -1, 0, 0),
                },
            };
            iconHost.Children.Add(badge);
        }

        layout.Children.Add(iconHost);

        var label = new TextBlock
        {
            Text = entry.Name,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = TryBrush(missing ? "TextMutedBrush" : "TextBrush", Brushes.Gainsboro),
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Height = 27,
            LineHeight = 13,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Margin = new Thickness(0, 4, 0, 0),
            VerticalAlignment = VerticalAlignment.Top,
        };
        Grid.SetRow(label, 1);
        layout.Children.Add(label);

        var tooltip = missing
            ? $"{entry.Name}\nTarget not found: {TargetInfo.Expand(entry.Target)}"
            : string.IsNullOrWhiteSpace(entry.Arguments)
                ? $"{entry.Name}\n{entry.Target}"
                : $"{entry.Name}\n{entry.Target} {entry.Arguments}";

        var tile = new Button
        {
            Style = (Style)FindResource("BtnTile"),
            Content = layout,
            Tag = entry,
            ToolTip = tooltip,
        };
        AutomationProperties.SetAutomationId(tile, "AppTile_" + entry.Id);
        AutomationProperties.SetName(tile, entry.Name);
        ToolTipService.SetShowDuration(tile, 10000);
        tile.Click += OnTileClick;
        return tile;
    }

    private static Brush TryBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (!_ready)
            return;

        if (WindowState == WindowState.Normal)
        {
            // The OS restored the window, which happens when the taskbar button is clicked.
            if (!_isOpen)
                Dispatcher.BeginInvoke(new Action(OpenPopupCore), DispatcherPriority.Loaded);
        }
        else if (WindowState == WindowState.Minimized)
        {
            _isOpen = false;
        }
    }

    private void OpenPopupCore()
    {
        if (!_ready || _isOpen || WindowState != WindowState.Normal)
            return;

        if (!_controller.Config.Collections.Contains(_config))
        {
            ClosePopup();
            return;
        }

        _isOpen = true;
        _errorVisible = false;
        ErrorStrip.Visibility = Visibility.Collapsed;
        ErrorText.Text = "";

        RefreshFromConfig();
        _lastButtonRect = TaskbarLocator.FindButton(WindowIdentity.CollectionAppId(_config.Id));
        ComputeLayout();
        ApplyPlacement();

        if (!IsActive)
            Activate();

        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (!_isOpen)
                return;
            var target = _tiles.Count > 0 ? (UIElement)_tiles[0] : BtnEdit;
            target.Focus();
            Keyboard.Focus(target);
        }));
    }

    private void ComputeLayout()
    {
        var count = _config.Apps.Count;
        if (count == 0)
        {
            _columns = 1;
            _widthDip = EmptyWidth;
            _heightDip = EmptyHeight + (_errorVisible ? ErrorHeight : 0);
            return;
        }

        _columns = count <= 4 ? count : count <= 6 ? 3 : 4;
        var rows = (int)Math.Ceiling(count / (double)_columns);
        var visibleRows = Math.Min(rows, MaxVisibleRows);
        var scrollbar = rows > (int)MaxVisibleRows ? ScrollbarAllowance : 0;

        _widthDip = _columns * TileExtentX + ContentMargin * 2 + BorderAllowance + scrollbar;
        _heightDip = HeaderHeight + ContentMargin * 2 + visibleRows * TileExtentY + BorderAllowance +
                     (_errorVisible ? ErrorHeight : 0);
    }

    private void ApplyPlacement()
    {
        if (_hwnd == IntPtr.Zero)
            return;
        ScreenGeometry.PlacePopup(_hwnd, _lastButtonRect, _widthDip, _heightDip);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (!_isOpen || _closingByCode)
            return;
        ClosePopup();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
            return;
        // "Close window" from the taskbar should only dismiss the popup, not stop LaunchR.
        e.Cancel = true;
        ClosePopup();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _controller.Theme.ThemeChanged -= OnThemeChanged;
        if (_hwnd != IntPtr.Zero)
            HwndSource.FromHwnd(_hwnd)?.RemoveHook(WndProc);
    }

    private void OnEditClick(object sender, RoutedEventArgs e)
    {
        _controller.OpenManager(_config.Id);
    }

    private void OnTileClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AppEntry entry } tile)
            return;

        var screenPoint = tile.PointToScreen(new Point(tile.ActualWidth / 2, tile.ActualHeight / 2));
        var screenX = (int)Math.Round(screenPoint.X);
        var screenY = (int)Math.Round(screenPoint.Y);
        var showYeah = _controller.Config.Settings.ShowYeah;
        var accent = _accentColor;

        var outcome = _controller.LaunchApp(entry);
        if (!outcome.Success)
        {
            ShowError(outcome.ErrorMessage ?? "Could not launch this app.");
            return;
        }

        ClosePopup();
        if (showYeah)
            _controller.ShowYeah(screenX, screenY, accent);
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorStrip.Visibility = Visibility.Visible;
        if (!_errorVisible)
        {
            _errorVisible = true;
            ComputeLayout();
            ApplyPlacement();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            ClosePopup();
            return;
        }

        if (_tiles.Count == 0)
            return;

        var current = _tiles.FindIndex(t => t.IsKeyboardFocusWithin || ReferenceEquals(t, Keyboard.FocusedElement));
        int next;
        switch (e.Key)
        {
            case Key.Left:
                next = current < 0 ? 0 : Math.Max(0, current - 1);
                break;
            case Key.Right:
                next = current < 0 ? 0 : Math.Min(_tiles.Count - 1, current + 1);
                break;
            case Key.Up:
                next = current < 0 ? 0 : Math.Max(0, current - _columns);
                break;
            case Key.Down:
                next = current < 0 ? 0 : Math.Min(_tiles.Count - 1, current + _columns);
                break;
            case Key.Home:
                next = 0;
                break;
            case Key.End:
                next = _tiles.Count - 1;
                break;
            default:
                return;
        }

        e.Handled = true;
        FocusTile(next);
    }

    private void FocusTile(int index)
    {
        if (index < 0 || index >= _tiles.Count)
            return;
        var tile = _tiles[index];
        tile.BringIntoView();
        tile.Focus();
        Keyboard.Focus(tile);
    }
}
