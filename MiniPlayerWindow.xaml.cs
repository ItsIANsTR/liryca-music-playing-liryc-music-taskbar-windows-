using liryc_music.Models;
using liryc_music.Services;
using System.Windows;
using System.Windows.Media.Animation;
using System.Threading.Tasks;

namespace liryc_music.Windows
{
    public partial class MiniPlayerWindow : Window
    {
        public MiniPlayerWindow(WindowsMediaService mediaService)
        {
            InitializeComponent();

            _mediaService = mediaService;

            MouseLeftButtonDown += (_, _) =>
            {
                DragMove();
            };
        }

        private string FormatTime(TimeSpan time)
        {
            return time.ToString(@"mm\:ss");
        }

        private async void PreviousButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await _mediaService.PreviousTrackAsync();
        }

        private async void NextButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await _mediaService.NextTrackAsync();
        }

        public void UpdatePlayback(TimeSpan position, TimeSpan duration)
        {
            if (duration.TotalSeconds <= 0)
            {
                MiniProgressBar.Value = 0;
                return;
            }
            CurrentTimeText.Text = FormatTime(position);
            DurationText.Text = FormatTime(duration);

            double progress = position.TotalSeconds / duration.TotalSeconds * 100;

            MiniProgressBar.Value = Math.Clamp(progress, 0, 100);
        }

        private async Task PlayTrackTransition()
        {
            _ = PlayTrackTransition();
            var fadeOut = new DoubleAnimation(
                1, 0,
                TimeSpan.FromMilliseconds(180));

            var fadeIn = new DoubleAnimation(
                0, 1,
                TimeSpan.FromMilliseconds(250));

            TrackInfoPanel.BeginAnimation(
                OpacityProperty,
                fadeOut);

            await Task.Delay(180);

            TrackInfoPanel.BeginAnimation(
                OpacityProperty,
                fadeIn);
        }

        public void UpdateTrack(TrackInfo? track)
        {
            if (track == null)
            {
                string trackKey = $"{track?.Title}|{track?.Artist}";

                if (trackKey != _lastTrackKey)
                {
                    _lastTrackKey = trackKey;
                    _ = PlayTrackTransition();
                }

                PlayPauseButton.Content = "▶";
                MiniTitleText.Text = "No music playing";
                MiniArtistText.Text = "Waiting for music...";
                MiniAlbumCover.Source = null;
                return;
            }

            MiniTitleText.Text = track.Title;
            MiniArtistText.Text = track.Artist;
            MiniAlbumCover.Source = track.AlbumCover;

            PlayPauseButton.Content = track.IsPlaying ? "Ⅱ" : "▶";

            MiniTitleText.Text = string.IsNullOrWhiteSpace(track.Title)
                ? "Unknown Title"
                : track.Title;

            MiniArtistText.Text = string.IsNullOrWhiteSpace(track.Artist)
                ? "Unknown Artist"
                : track.Artist;

            MiniAlbumCover.Source = track.AlbumCover;
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void PlayPauseButton_Click(
        object sender,
        RoutedEventArgs e)
        {
            await _mediaService.TogglePlaybackAsync();
        }
        private readonly WindowsMediaService _mediaService;
        private string _lastTrackKey = "";
    }
}