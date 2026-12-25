using liryc_music.Core.Lyrics;
using liryc_music.Models;
using liryc_music.Services;
using liryc_music.Settings;
using liryc_music.Windows;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace liryc_music
{
    public partial class MainWindow : Window
    {
        private const int HOTKEY_ID = 9000;
        private const int WM_HOTKEY = 0x0312;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;

        private const uint VK_V = 0x56;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(
            IntPtr hWnd,
            int id,
            uint fsModifiers,
            uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(
            IntPtr hWnd,
            int id);
        private readonly WindowsMediaService _mediaService;
        private readonly OnlineLyricsService _lyricsService;
        private readonly LyricsManager _lyricsManager;
        private readonly LyricsSynchronizer _lyricsSynchronizer;
        private readonly DispatcherTimer _lyricsTimer;
        private FloatingLyricsWindow? _floatingLyricsWindow;
        private SettingsWindow? _settingsWindow;

        private string? _lastLyricsTrackKey;
        private int _lyricsTransitionVersion = 0;
        private double _animationSpeed = 220;
        private int _lastDisplayedLyricIndex = int.MinValue;
        private readonly SettingsManager _settingsManager = new();

        private MiniPlayerWindow? _miniPlayerWindow;
        private QuickSettingsWindow? _quickSettingsWindow;
        private TaskbarWindow? _taskbarWindow;
        private TrackInfo? _currentTrack;
        private const int QUICK_SETTINGS_HOTKEY_ID = 9001;
        private const uint VK_Q = 0x51;

        private void OpenMiniPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            if (_miniPlayerWindow == null || !_miniPlayerWindow.IsLoaded)
            {
                _miniPlayerWindow = new MiniPlayerWindow(_mediaService);
                _miniPlayerWindow.Closed += (_, _) => _miniPlayerWindow = null;
            }

            if (!_miniPlayerWindow.IsVisible)
                _miniPlayerWindow.Show();
            else
                _miniPlayerWindow.Activate();
                _miniPlayerWindow.UpdateTrack(_currentTrack);
        }

        private void OpenSettingsWindow()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(
                    _settingsManager.CurrentSettings
                );

                _settingsWindow.TextColorChanged += color =>
                {
                    if (color is SolidColorBrush brush)
                    {
                        _settingsManager.CurrentSettings.TextColor =
                            brush.Color.ToString();
                    }

                    _floatingLyricsWindow?.UpdateTextColor(color);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.GlowColorChanged += color =>
                {
                    if (color is SolidColorBrush brush)
                    {
                        _settingsManager.CurrentSettings.GlowColor =
                            brush.Color.ToString();
                    }

                    _floatingLyricsWindow?.UpdateGlowColor(color);
                    _settingsManager.SaveSettings();
                };

                _settingsWindow.GlowPresetChanged += preset =>
                {
                    _settingsManager.CurrentSettings.GlowPreset = preset;

                    _floatingLyricsWindow?.UpdateGlowPreset(preset);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.GlowIntensityChanged += intensity =>
                {
                    _settingsManager.CurrentSettings.GlowIntensity = intensity;

                    _floatingLyricsWindow?.UpdateGlowIntensity(intensity);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.FontSizeChanged += fontSize =>
                {
                    _settingsManager.CurrentSettings.FontSize = fontSize;

                    _floatingLyricsWindow?.UpdateFontSize(fontSize);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.BackgroundTransparencyChanged += transparency =>
                {
                    _settingsManager.CurrentSettings.BackgroundTransparency =
                        transparency;

                    _floatingLyricsWindow?.UpdateBackgroundTransparency(transparency);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.AnimationSpeedChanged += speed =>
                {
                    _animationSpeed = speed;

                    _settingsManager.CurrentSettings.AnimationSpeed = speed;

                    _floatingLyricsWindow?.UpdateAnimationSpeed(speed);

                    _settingsManager.SaveSettings();
                };

                _settingsWindow.Closed += (_, _) =>
                {
                    _settingsWindow = null;
                };
            }

            if (!_settingsWindow.IsVisible)
            {
                _settingsWindow.Show();
            }

            _settingsWindow.Activate();
        }


        public MainWindow()
        {
            InitializeComponent();

            SourceInitialized += MainWindow_SourceInitialized;
            Closed += MainWindow_Closed;

            _animationSpeed = _settingsManager.CurrentSettings.AnimationSpeed;
            _mediaService = new WindowsMediaService();
            _lyricsService = new OnlineLyricsService();
            _lyricsManager = new LyricsManager();
            _lyricsSynchronizer = new LyricsSynchronizer();

            _lyricsTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };

            _lyricsTimer.Tick += LyricsTimer_Tick;

            _mediaService.TrackChanged += OnTrackChanged;

            Loaded += MainWindow_Loaded;
            _taskbarWindow = new TaskbarWindow();
            _taskbarWindow.Show();
        }



        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                await _mediaService.InitializeAsync();
                _lyricsTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Gagal menghubungkan Windows Media:\n{ex.Message}",
                    "Lyrica Desktop",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private void ToggleQuickSettings()
        {
            if (_quickSettingsWindow == null)
            {
                _quickSettingsWindow = new QuickSettingsWindow();

                _quickSettingsWindow.Closed += (_, _) =>
                {
                    _quickSettingsWindow = null;
                };
            }

            _quickSettingsWindow.TogglePanel();
        }

        private void OpenFloatingLyricsWindow()
        {
            if (_floatingLyricsWindow == null)
            {
                _floatingLyricsWindow = new FloatingLyricsWindow();

                _floatingLyricsWindow.Closed += (_, _) =>
                {
                    _floatingLyricsWindow = null;
                };
            }

            var settings = _settingsManager.CurrentSettings;

            // Terapkan warna teks
            var textColor = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(settings.TextColor)
            );

            _floatingLyricsWindow.UpdateTextColor(textColor);
             var glowColor = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(settings.GlowColor)
            );

            _floatingLyricsWindow.UpdateGlowColor(glowColor);

            // Terapkan pengaturan tampilan
            _floatingLyricsWindow.UpdateGlowIntensity(
                settings.GlowIntensity
            );

            _floatingLyricsWindow.UpdateGlowPreset(
                settings.GlowPreset
             );

            _floatingLyricsWindow.UpdateFontSize(
                settings.FontSize
            );

            _floatingLyricsWindow.UpdateBackgroundTransparency(
                settings.BackgroundTransparency
            );

            // Terapkan kecepatan animasi
            _animationSpeed = settings.AnimationSpeed;

            _floatingLyricsWindow.UpdateAnimationSpeed(
                settings.AnimationSpeed
            );

            // Perbarui lirik
            _floatingLyricsWindow.UpdateLyrics(
                PreviousLyricText.Text,
                LyricsPlaceholderText.Text,
                NextLyricText.Text
            );

            if (!_floatingLyricsWindow.IsVisible)
            {
                _floatingLyricsWindow.Show();
            }

            _floatingLyricsWindow.Activate();
        }


        private void OpenFloatingLyricsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFloatingLyricsWindow();
        }

        private void OnTrackChanged(TrackInfo? track)
        {
            Dispatcher.Invoke(() =>
            {
                _currentTrack = track;
                _miniPlayerWindow?.UpdateTrack(track);
                _taskbarWindow?.UpdateTrack(track);

                if (track == null)
                {
                    _lastLyricsTrackKey = null;
                    _lastDisplayedLyricIndex = int.MinValue;

                    Title = "Lyrica Desktop - Tidak ada musik";

                    TitleText.Text = "No music playing";
                    ArtistText.Text = "Waiting for music...";
                    AlbumText.Text = "Album: -";

                    PlaybackStatusText.Text = "Status: -";
                    PositionText.Text = "00:00";
                    DurationText.Text = "00:00";

                    PreviousLyricText.Text = "";
                    LyricsPlaceholderText.Text = "Waiting for lyrics...";
                    NextLyricText.Text = "";

                    _floatingLyricsWindow?.UpdateLyrics(
                        "",
                        "Waiting for lyrics...",
                        ""
                    );

                    _lyricsManager.ClearLyrics();

                    return;
                }

                Title = $"Lyrica Desktop - {track.Title}";

                TitleText.Text = track.Title;
                ArtistText.Text = track.Artist;
                AlbumText.Text = $"Album: {track.Album}";

                PlaybackStatusText.Text =
                    track.IsPlaying ? "Status: Playing" : "Status: Paused";

                PositionText.Text = FormatTime(track.Position);
                DurationText.Text = FormatTime(track.Duration);

                string trackKey =
                    $"{track.Title}|{track.Artist}|{track.Album}";

                if (_lastLyricsTrackKey != trackKey)
                {
                    _lastLyricsTrackKey = trackKey;
                    _lastDisplayedLyricIndex = int.MinValue;

                    PreviousLyricText.Text = "";
                    LyricsPlaceholderText.Text = "Searching lyrics...";
                    NextLyricText.Text = "";

                    _floatingLyricsWindow?.UpdateLyrics(
                        "",
                        "Searching lyrics...",
                        ""
                    );

                    _ = LoadLyricsAsync(track);
                }
            });
        }

        private async Task LoadLyricsAsync(TrackInfo track)
        {
            try
            {
                var lyrics = await _lyricsService.GetLyricsAsync(track);

                await Dispatcher.InvokeAsync(() =>
                {
                    if (_lastLyricsTrackKey !=
                        $"{track.Title}|{track.Artist}|{track.Album}")
                    {
                        return;
                    }

                    _lyricsManager.SetLyrics(lyrics);

                    if (lyrics.Count == 0)
                    {
                        LyricsPlaceholderText.Text = "Lyrics not found.";

                        _floatingLyricsWindow?.UpdateLyrics(
                            "",
                            "Lyrics not found.",
                            ""
                        );

                        return;
                    }

                    System.Diagnostics.Debug.WriteLine(
                        $"Berhasil mendapatkan {lyrics.Count} baris lirik."
                    );
                });
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    LyricsPlaceholderText.Text = "Failed to load lyrics.";

                    _floatingLyricsWindow?.UpdateLyrics(
                        "",
                        "Failed to load lyrics.",
                        ""
                    );
                });

                System.Diagnostics.Debug.WriteLine(
                    $"Gagal mengambil lirik: {ex.Message}"
                );
            }
        }

        private void LyricsTimer_Tick(object? sender, EventArgs e)
        {
            TimeSpan position = _mediaService.GetCurrentPosition();

            _miniPlayerWindow?.UpdatePlayback(
                position,
                _currentTrack?.Duration ?? TimeSpan.Zero
            );

            PositionText.Text = FormatTime(position);

            var lyrics = _lyricsManager.Lyrics;

            if (lyrics.Count == 0)
            {
                AnimateLyricsUpdate(
                    -2,
                    "",
                    "Waiting for lyrics...",
                    ""
                );

                return;
            }

            int currentIndex = GetCurrentLyricIndex(position);

            if (currentIndex == -1)
            {
                AnimateLyricsUpdate(
                    -1,
                    "",
                    "♪",
                    lyrics[0].Text
                );

                return;
            }

            string previous =
                currentIndex > 0
                    ? lyrics[currentIndex - 1].Text
                    : "";

            string current = lyrics[currentIndex].Text;

            string next =
                currentIndex < lyrics.Count - 1
                    ? lyrics[currentIndex + 1].Text
                    : "";

            AnimateLyricsUpdate(
                currentIndex,
                previous,
                current,
                next
            );
        }


        private void AnimateLyricsUpdate(
            int currentIndex,
            string previous,
            string current,
            string next)
        {
            if (_lastDisplayedLyricIndex == currentIndex)
                return;

            _lastDisplayedLyricIndex = currentIndex;

            int version = ++_lyricsTransitionVersion;

            double speedRatio = _animationSpeed / 220.0;

            var fadeOut = new DoubleAnimation
            {
                To = 0.15,
                Duration = TimeSpan.FromMilliseconds(100 * speedRatio)
            };

            fadeOut.Completed += (_, _) =>
            {
                if (version != _lyricsTransitionVersion)
                    return;

                PreviousLyricText.Text = previous;
                LyricsPlaceholderText.Text = current;
                NextLyricText.Text = next;

                _floatingLyricsWindow?.UpdateLyrics(
                    previous,
                    current,
                    next
                );

                var fadeIn = new DoubleAnimation
                {
                    From = 0.15,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(180 * speedRatio)
                };

                PreviousLyricContainer.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);

                CurrentLyricContainer.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);

                NextLyricContainer.BeginAnimation(
                    UIElement.OpacityProperty, fadeIn);
            };

            PreviousLyricContainer.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);

            CurrentLyricContainer.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);

            NextLyricContainer.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);
        }


        private int GetCurrentLyricIndex(TimeSpan position)
        {
            return _lyricsSynchronizer.GetCurrentIndex(
                _lyricsManager.Lyrics,
                position
            );
        }

        private static string FormatTime(TimeSpan time)
        {
            if (time < TimeSpan.Zero)
                time = TimeSpan.Zero;

            return time.ToString(@"mm\:ss");
        }

        private void SettingsButton_Click(
            object sender,
            RoutedEventArgs e)
                {
                    OpenSettingsWindow();
        }

        private void MainWindow_SourceInitialized(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;

            HwndSource.FromHwnd(hwnd)?.AddHook(MainWindow_HwndHook);

            bool registered = RegisterHotKey(
                hwnd,
                HOTKEY_ID,
                MOD_CONTROL | MOD_ALT | MOD_NOREPEAT,
                VK_V);

            RegisterHotKey(
                new WindowInteropHelper(this).Handle,
                QUICK_SETTINGS_HOTKEY_ID,
                MOD_CONTROL | MOD_ALT | MOD_NOREPEAT,
                VK_Q);

            if (!registered)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Ctrl+Alt+V gagal didaftarkan. Error: {Marshal.GetLastWin32Error()}");
            }
        }


        private IntPtr MainWindow_HwndHook(
            IntPtr hwnd,
            int msg,
            IntPtr wParam,
            IntPtr lParam,
            ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                if (wParam.ToInt32() == HOTKEY_ID)
                {
                    if (_floatingLyricsWindow != null && _floatingLyricsWindow.IsVisible)
                    {
                        _floatingLyricsWindow.ToggleClickThrough();
                    }

                    handled = true;
                }
                else if (wParam.ToInt32() == QUICK_SETTINGS_HOTKEY_ID)
                {
                    ToggleQuickSettings();
                    handled = true;
                }
            }

            return IntPtr.Zero;
        }


        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;

            if (hwnd != IntPtr.Zero)
                UnregisterHotKey(hwnd, HOTKEY_ID);
                UnregisterHotKey(
                    new WindowInteropHelper(this).Handle,
                    QUICK_SETTINGS_HOTKEY_ID);
                    }
    }
}
