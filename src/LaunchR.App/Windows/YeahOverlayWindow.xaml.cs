using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LaunchR.Services;

namespace LaunchR.Windows;

/// <summary>
/// A small click-through overlay that shows the stylised "Yeah!" graphic popping up, floating
/// upwards, shrinking and fading from the point where an app was launched.
/// Falls back to styled text if the graphic resource cannot be loaded.
/// </summary>
public partial class YeahOverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x20;
    private const int WsExToolWindow = 0x80;
    private const int WsExNoActivate = 0x08000000;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    public YeahOverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var style = GetWindowLong(hwnd, GwlExStyle);
            SetWindowLong(hwnd, GwlExStyle, style | WsExTransparent | WsExToolWindow | WsExNoActivate);
        };
    }

    public void Play(int screenX, int screenY, Color accent, string fallbackText = "Yeah!")
    {
        if (YeahImage.Source is null)
        {
            YeahImage.Visibility = Visibility.Collapsed;
            FallbackText.Visibility = Visibility.Visible;
            FallbackText.Text = fallbackText;
            FallbackText.Foreground = new SolidColorBrush(accent);
        }

        Opacity = 0;
        Show();
        var hwnd = new WindowInteropHelper(this).Handle;
        ScreenGeometry.PlaceOverlayNear(hwnd, screenX, screenY, Width, Height);

        var easeOut = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        var easeIn = new QuadraticEase { EasingMode = EasingMode.EaseIn };

        // Pop in quickly, then shrink away to nothing.
        var scaleX = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new DiscreteDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                new EasingDoubleKeyFrame { Value = 1.08, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(210)), EasingFunction = easeOut },
                new EasingDoubleKeyFrame { Value = 0.08, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1150)), EasingFunction = easeIn },
            },
        };
        var scaleY = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new DiscreteDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                new EasingDoubleKeyFrame { Value = 1.08, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(210)), EasingFunction = easeOut },
                new EasingDoubleKeyFrame { Value = 0.08, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1150)), EasingFunction = easeIn },
            },
        };
        StageScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        StageScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);

        // Float slowly upwards (the window is tall enough that the graphic is never clipped).
        var rise = new DoubleAnimation(0, -82, TimeSpan.FromMilliseconds(1150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        StageTranslate.BeginAnimation(TranslateTransform.YProperty, rise);

        // Fade in quickly, hold, then fade out while shrinking.
        var fade = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                new EasingDoubleKeyFrame { Value = 1, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90)) },
                new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(520))),
                new EasingDoubleKeyFrame { Value = 0, KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1150)) },
            },
        };
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }
}
