
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace liryc_music.Windows
{
    public partial class FloatingLyricsWindow : Window
    {
        private int _transitionVersion = 0;
        private double _animationSpeed = 220;
        private double _glowIntensity = 75;
        private string _glowPreset = "Neon";

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(
            IntPtr hWnd,
            int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(
            IntPtr hWnd,
            int nIndex,
            IntPtr dwNewLong);
        private bool _isClickThrough = false;

        public void SetClickThrough(bool enabled)
        {
            var hwnd = new WindowInteropHelper(this).Handle;

            if (hwnd == IntPtr.Zero)
                return;

            long extendedStyle = GetWindowLongPtr(
                hwnd, GWL_EXSTYLE).ToInt64();

            if (enabled)
            {
                extendedStyle |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE;
            }
            else
            {
                extendedStyle &= ~(WS_EX_TRANSPARENT | WS_EX_NOACTIVATE);
            }

            SetWindowLongPtr(
                hwnd,
                GWL_EXSTYLE,
                new IntPtr(extendedStyle));

            _isClickThrough = enabled;
        }
        public void ToggleClickThrough()
        {
            SetClickThrough(!_isClickThrough);
        }

        public void UpdateAnimationSpeed(double speed)
        {
            _animationSpeed = Math.Clamp(speed, 50, 500);
        }


        public void UpdateBackgroundTransparency(double transparency)
        {
            transparency = Math.Clamp(transparency, 0, 100);

            byte alpha = (byte)Math.Round(
                255 * (1 - transparency / 100.0)
            );

            FloatingBackground.Background =
                new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(
                        alpha, 17, 17, 22
                    )
                );
        }


        public FloatingLyricsWindow()
        {
            InitializeComponent();

            MouseLeftButtonDown += FloatingLyricsWindow_MouseLeftButtonDown;
        }

        public void UpdateLyrics(
            string previous,
            string current,
            string next)
        {
            if (FloatingPreviousLyric.Text == previous &&
                FloatingCurrentLyric.Text == current &&
                FloatingNextLyric.Text == next)
            {
                return;
            }

            int version = ++_transitionVersion;
            double speedRatio = _animationSpeed / 220.0;
            var fadeOut = new DoubleAnimation
            {
                To = 0.15,
                Duration = TimeSpan.FromMilliseconds(120 * speedRatio)
            };

            fadeOut.Completed += (_, _) =>
            {
                if (version != _transitionVersion)
                    return;

                FloatingPreviousLyric.Text = previous;
                FloatingCurrentLyric.Text = current;
                FloatingNextLyric.Text = next;

                var fadeIn = new DoubleAnimation
                {
                    From = 0.15,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(220 * speedRatio),
                    EasingFunction = new QuadraticEase
                    {
                        EasingMode = EasingMode.EaseOut
                    }
                };

                FloatingPreviousLyric.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);

                FloatingCurrentLyric.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);

                FloatingNextLyric.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);
            };

            FloatingPreviousLyric.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);

            FloatingCurrentLyric.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);

            FloatingNextLyric.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);
        }


        public void UpdateTextColor(System.Windows.Media.Brush color)
        {
            FloatingPreviousLyric.Foreground = color;
            FloatingCurrentLyric.Foreground = color;
            FloatingNextLyric.Foreground = color;

            // Update warna glow pada lirik utama
            if (FloatingCurrentLyric.Effect is System.Windows.Media.Effects.DropShadowEffect glow)
            {
                glow.Color = ((System.Windows.Media.SolidColorBrush)color).Color;
            }
        }

        public void UpdateGlowColor(System.Windows.Media.Brush color)
        {
            if (FloatingCurrentLyric.Effect is System.Windows.Media.Effects.DropShadowEffect glow &&
                color is System.Windows.Media.SolidColorBrush solidBrush)
            {
                glow.Color = solidBrush.Color;
            }
        }

        public void UpdateGlowIntensity(double intensity)
        {
            _glowIntensity = Math.Clamp(intensity, 0, 100);
            ApplyGlowSettings();
        }

        public void UpdateGlowPreset(string preset)
        {
            _glowPreset = preset;
            ApplyGlowSettings();
        }

        private void ApplyGlowSettings()
        {
            if (FloatingCurrentLyric.Effect is not System.Windows.Media.Effects.DropShadowEffect glow)
                return;

            double baseBlur;
            double baseOpacity;

            switch (_glowPreset)
            {
                case "Soft":
                    baseBlur = 25;
                    baseOpacity = 0.55;
                    break;

                case "Ultra Neon":
                    baseBlur = 100;
                    baseOpacity = 1.0;
                    break;

                default:
                    baseBlur = 75;
                    baseOpacity = 1.0;
                    break;
            }

            double intensityRatio = _glowIntensity / 100.0;

            glow.BlurRadius = baseBlur;
            glow.Opacity = baseOpacity * intensityRatio;
            glow.ShadowDepth = 0;
            glow.Direction = 0;
            glow.RenderingBias =
                System.Windows.Media.Effects.RenderingBias.Quality;
        }


        public void UpdateFontSize(double fontSize)
        {
            FloatingPreviousLyric.FontSize = fontSize * 0.73;
            FloatingCurrentLyric.FontSize = fontSize;
            FloatingNextLyric.FontSize = fontSize * 0.73;
        }


        private void FloatingLyricsWindow_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
