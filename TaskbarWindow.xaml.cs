using liryc_music.Integration;
using liryc_music.Models;
using liryc_music.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using NAudio.Wave;
using System.Linq;
using NAudio.Dsp;

namespace liryc_music.Windows
{
    public partial class TaskbarWindow : Window
    {
        private WasapiRecorder? _visualizerCapture;
        private readonly object _audioLevelLock = new();
        private readonly DispatcherTimer _visualizerTimer = new();
        private Rectangle[] _visualizerBars = [];
        private float[] _frequencyLevels = new float[12];
        private readonly object _frequencyLock = new();
        private Complex[] _fftBuffer = new Complex[1024];
        private int _fftSampleIndex = 0;
        private readonly object _fftLock = new();



            private void ProcessFFT()
            {
                const int fftSize = 1024;
                const int barCount = 12;
                const double sampleRate = 44100.0;

                // Windowing untuk mengurangi kebocoran frekuensi
                for (int i = 0; i < fftSize; i++)
                {
                    double window = 0.5 * (
                        1 - Math.Cos(2 * Math.PI * i / (fftSize - 1)));

                    _fftBuffer[i].X *= (float)window;
                }

                // Jalankan FFT
                FastFourierTransform.FFT(
                    true,
                    10,
                    _fftBuffer);

                float[] levels = new float[barCount];

                double minFrequency = 500;
                double maxFrequency = 12000;

                for (int bar = 0; bar < barCount; bar++)
                {
                    double startFrequency = minFrequency *
                        Math.Pow(maxFrequency / minFrequency,
                            (double)bar / barCount);

                    double endFrequency = minFrequency *
                        Math.Pow(maxFrequency / minFrequency,
                            (double)(bar + 1) / barCount);

                    int startBin = Math.Max(
                        1,
                        (int)(startFrequency * fftSize / sampleRate));

                    int endBin = Math.Min(
                        fftSize / 2,
                        (int)(endFrequency * fftSize / sampleRate));

                    double peak = 0;

                    for (int bin = startBin; bin <= endBin; bin++)
                    {
                        double real = _fftBuffer[bin].X;
                        double imaginary = _fftBuffer[bin].Y;

                        double magnitude = Math.Sqrt(
                            real * real + imaginary * imaginary);

                        peak = Math.Max(peak, magnitude);
                    }

                    levels[bar] = (float)Math.Clamp(
                    peak * 0.2,
                    0,
                    1);
                }
            float maxLevel = levels.Max();

            if (maxLevel > 0.0001f)
            {
                for (int i = 0; i < levels.Length; i++)
                {
                    levels[i] = Math.Clamp(
                        levels[i] / 0.05f,
                        0,
                        1);
                
            }
            }

            lock (_frequencyLock)
                {
                    Array.Copy(
                        levels,
                        _frequencyLevels,
                        barCount);
                }
            System.Diagnostics.Debug.WriteLine(
            $"FFT Levels: {string.Join(", ", levels.Select(x => x.ToString("F3")))}");

            // Bersihkan buffer untuk sampel berikutnya
            Array.Clear(_fftBuffer, 0, fftSize);
            }

        public void UpdateTrack(TrackInfo? track)
        {
            if (track == null)
            {
                TaskbarSongTitle.Text = "No music playing";
                TaskbarArtist.Text = "Waiting for music...";
                return;
            }

            TaskbarSongTitle.Text = track.Title;
            TaskbarArtist.Text = track.Artist;
        }

        private void VolumeButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            bool muted = _audioService.IsMuted();

            _audioService.SetMute(!muted);

            VolumeButton.Content = muted ? "🔊" : "🔇";
        }

        private void VolumeSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
                {
                    VolumePercentage.Text = $"{(int)e.NewValue}%";

                    if (_isUpdatingVolume)
                        return;

                    _audioService.SetVolume((float)e.NewValue);
                }


                public void UpdateWorkspace()
                {
                    var workspaceData = _glazeWmService.GetWorkspaces();

                    Border[] workspaces =
                    {
                Workspace1, Workspace2, Workspace3,
                Workspace4, Workspace5, Workspace6,
                Workspace7, Workspace8, Workspace9
            };

                    Ellipse[] dots =
                    {
                WorkspaceDot1, WorkspaceDot2, WorkspaceDot3,
                WorkspaceDot4, WorkspaceDot5, WorkspaceDot6,
                WorkspaceDot7, WorkspaceDot8, WorkspaceDot9
            };

            for (int i = 0; i < workspaces.Length; i++)
            {
                string name = (i + 1).ToString();

                WorkspaceInfo? info = workspaceData.Find(
                    w => w.Name == name);

                bool isActive = info?.IsActive == true;
                bool isOccupied = info?.IsOccupied == true;

                workspaces[i].Background = isActive
                    ? new SolidColorBrush(Color.FromArgb(51, 56, 221, 245))
                    : Brushes.Transparent;

                workspaces[i].BorderBrush = isActive
                    ? new SolidColorBrush(Color.FromRgb(56, 221, 245))
                    : Brushes.Transparent;

                if (workspaces[i].Child is StackPanel panel &&
                    panel.Children[0] is TextBlock text)
                {
                    text.Foreground = isActive
                        ? Brushes.White
                        : isOccupied
                            ? Brushes.Orange
                            : new SolidColorBrush(Color.FromRgb(56, 221, 245));
                }

                dots[i].Fill = isOccupied
                    ? isActive
                        ? new SolidColorBrush(Color.FromRgb(56, 221, 245))
                        : Brushes.Orange
                    : Brushes.Transparent;
            }
        }

        private readonly DispatcherTimer _clockTimer;
        private readonly GlazeWmService _glazeWmService = new();
        private readonly CancellationTokenSource _workspaceListenerCts = new();
        private Task? _workspaceListenerTask;
        private readonly AudioService _audioService = new();
        private bool _isUpdatingVolume = false;

        private void Workspace_MouseLeftButtonDown(
    object sender,
    MouseButtonEventArgs e)
        {
            if (sender is Border border)
            {
                string workspaceName = border.Tag?.ToString() ?? "";

                System.Diagnostics.Debug.WriteLine(
                    $"Workspace clicked: {workspaceName}");

                _glazeWmService.FocusWorkspace(workspaceName);
            }
        }

        public TaskbarWindow()
        {
            InitializeComponent();

            // Audio Visualizer: 12 bars seperti YASB
            for (int i = 0; i < 12; i++)
            {
                var bar = new Rectangle
                {
                    Width = 2,
                    Height = 3,
                    RadiusX = 1,
                    RadiusY = 1,

                    Fill = new SolidColorBrush(
                        Color.FromRgb(116, 199, 236)),

                    Margin = new Thickness(2, 0, 2, 0),

                    VerticalAlignment = VerticalAlignment.Bottom
                };

                VisualizerBarsPanel.Children.Add(bar);
            }

            _visualizerBars = VisualizerBarsPanel.Children
                .OfType<Rectangle>()
                .ToArray();

            // Visualizer animation
            _visualizerTimer.Interval =
                TimeSpan.FromMilliseconds(40);


            _visualizerTimer.Tick += (_, _) =>
            {
                float[] levels = new float[12];

                lock (_frequencyLock)
                {
                    Array.Copy(_frequencyLevels, levels, 12);
                }

                for (int i = 0; i < _visualizerBars.Length; i++)
                {
                    double currentLevel = levels[i];

                    double height = 2 + currentLevel * 30;

                    _visualizerBars[i].Height =
                        Math.Clamp(height, 2, 12);
                }
            };

            _visualizerTimer.Start();
            _visualizerCapture = new WasapiRecorderBuilder()
            .WithLoopbackCapture()
            .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2))
            .Build();


            _visualizerCapture.DataAvailable += (buffer, flags, _, _) =>
            {
                int sampleCount = buffer.Length / sizeof(float);

                lock (_fftLock)
                {
                    for (int i = 0; i < sampleCount; i += 2)
                    {
                        if (i + 1 >= sampleCount)
                            break;

                        float left = BitConverter.ToSingle(
                            buffer.Slice(i * sizeof(float), sizeof(float)));

                        float right = BitConverter.ToSingle(
                            buffer.Slice((i + 1) * sizeof(float), sizeof(float)));

                        float sample = (left + right) * 0.5f;

                        _fftBuffer[_fftSampleIndex].X = sample;
                        _fftBuffer[_fftSampleIndex].Y = 0;

                        _fftSampleIndex++;

                        if (_fftSampleIndex >= _fftBuffer.Length)
                        {
                            ProcessFFT();
                            _fftSampleIndex = 0;
                        }
                    }
                }
            };


            _visualizerCapture.StartRecording();

            _isUpdatingVolume = true;

            VolumeSlider.Value = _audioService.GetVolume();
            VolumePercentage.Text = $"{(int)VolumeSlider.Value}%";
            VolumeButton.Content = _audioService.IsMuted() ? "🔇" : "🔊";

            _isUpdatingVolume = false;

            VolumeSlider.ValueChanged += VolumeSlider_ValueChanged;
            VolumeButton.Click += VolumeButton_Click;
            UpdateWorkspace();
            _workspaceListenerTask = _glazeWmService.ListenWorkspaceChangesAsync(
                workspaceName =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateWorkspace();
                    });
                },
                _workspaceListenerCts.Token);
            _clockTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };

            _clockTimer.Tick += (_, _) =>
            {
                TaskbarClock.Text = DateTime.Now.ToString("HH:mm");
                TaskbarDate.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy");
            }; 

            TaskbarClock.Text = DateTime.Now.ToString("HH:mm");
            TaskbarDate.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy");
            _clockTimer.Start();

            Closed += (_, _) =>
            {
                _clockTimer.Stop();
                _workspaceListenerCts.Cancel();
                _visualizerTimer.Stop();
                _visualizerCapture?.StopRecording();
                _visualizerCapture?.Dispose();
            };
        }
    }
}

