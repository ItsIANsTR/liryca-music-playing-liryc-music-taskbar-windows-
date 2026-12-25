using liryc_music.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using System.IO;
using System.Windows.Media;
using Windows.Storage.Streams;

namespace liryc_music.Services
{
    public class WindowsMediaService
    {
        private GlobalSystemMediaTransportControlsSessionManager? _manager;

        private GlobalSystemMediaTransportControlsSession? _currentSession;


        public async Task TogglePlaybackAsync()
        {
            if (_currentSession == null)
                return;

            try
            {
                var playbackInfo = _currentSession.GetPlaybackInfo();

                if (playbackInfo.PlaybackStatus ==
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                {
                    await _currentSession.TryPauseAsync();
                }
                else
                {
                    await _currentSession.TryPlayAsync();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Playback error: {ex.Message}"
                );
            }
        }

        public async Task PreviousTrackAsync()
        {
            if (_currentSession == null)
                return;

            try
            {
                await _currentSession.TrySkipPreviousAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        public async Task NextTrackAsync()
        {
            if (_currentSession == null)
                return;

            try
            {
                await _currentSession.TrySkipNextAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        public TimeSpan GetCurrentPosition()
        {
            if (_currentSession == null)
                return TimeSpan.Zero;

            try
            {
                var timeline = _currentSession.GetTimelineProperties();
                var playbackInfo = _currentSession.GetPlaybackInfo();

                TimeSpan position = timeline.Position;

                if (playbackInfo.PlaybackStatus ==
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                {
                    TimeSpan elapsed =
                        DateTimeOffset.UtcNow - timeline.LastUpdatedTime;

                    double playbackRate =
                        playbackInfo.PlaybackRate ?? 1.0;

                    if (elapsed > TimeSpan.Zero &&
                        elapsed < TimeSpan.FromMinutes(1))
                    {
                        position += TimeSpan.FromTicks(
                            (long)(elapsed.Ticks * playbackRate)
                        );
                    }
                }

                return position < TimeSpan.Zero
                    ? TimeSpan.Zero
                    : position;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
                return TimeSpan.Zero;
            }
        }


        public event Action<TrackInfo?>? TrackChanged;

        public async Task InitializeAsync()
        {
            _manager =
                await GlobalSystemMediaTransportControlsSessionManager
                    .RequestAsync();

            _manager.CurrentSessionChanged += OnCurrentSessionChanged;

            await AttachCurrentSessionAsync();
        }

        private async void OnCurrentSessionChanged(
            GlobalSystemMediaTransportControlsSessionManager sender,
            CurrentSessionChangedEventArgs args)
        {
            try
            {
                await AttachCurrentSessionAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private async Task AttachCurrentSessionAsync()
        {
            if (_currentSession != null)
            {
                _currentSession.MediaPropertiesChanged -=
                    OnMediaPropertiesChanged;

                _currentSession.PlaybackInfoChanged -=
                    OnPlaybackInfoChanged;

                _currentSession.TimelinePropertiesChanged -=
                    OnTimelinePropertiesChanged;
            }

            _currentSession = _manager?.GetCurrentSession();

            if (_currentSession == null)
            {
                TrackChanged?.Invoke(null);
                return;
            }

            _currentSession.MediaPropertiesChanged +=
                OnMediaPropertiesChanged;

            _currentSession.PlaybackInfoChanged +=
                OnPlaybackInfoChanged;

            _currentSession.TimelinePropertiesChanged +=
                OnTimelinePropertiesChanged;

            await ReadCurrentTrackAsync();
        }

        private async void OnMediaPropertiesChanged(
            GlobalSystemMediaTransportControlsSession sender,
            MediaPropertiesChangedEventArgs args)
        {
            await RefreshSafelyAsync();
        }

        private async void OnPlaybackInfoChanged(
            GlobalSystemMediaTransportControlsSession sender,
            PlaybackInfoChangedEventArgs args)
        {
            await RefreshSafelyAsync();
        }

        private async void OnTimelinePropertiesChanged(
            GlobalSystemMediaTransportControlsSession sender,
            TimelinePropertiesChangedEventArgs args)
        {
            await RefreshSafelyAsync();
        }

        private async Task RefreshSafelyAsync()
        {
            try
            {
                await ReadCurrentTrackAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private async Task ReadCurrentTrackAsync()
        {
            var session = _currentSession;

            if (session == null)
            {
                TrackChanged?.Invoke(null);
                return;
            }

            var properties =
                await session.TryGetMediaPropertiesAsync();
            BitmapImage? albumCover = null;

            if (properties.Thumbnail != null)
            {
                try
                {
                    using var stream =
                        await properties.Thumbnail.OpenReadAsync();

                    var bitmap = new BitmapImage();

                    await bitmap.Dispatcher.InvokeAsync(() =>
                    {
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream.AsStream();
                        bitmap.EndInit();
                        bitmap.Freeze();
                    });

                    albumCover = bitmap;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Gagal membaca album cover: {ex.Message}"
                    );
                }
            }

            var playbackInfo = session.GetPlaybackInfo();

            var timeline = session.GetTimelineProperties();

            var track = new TrackInfo
            {
                Title = properties.Title ?? string.Empty,
                Artist = properties.Artist ?? string.Empty,
                Album = properties.AlbumTitle ?? string.Empty,
                AlbumCover = albumCover,

                Duration = timeline.EndTime - timeline.StartTime,
                Position = timeline.Position,

                IsPlaying =
        playbackInfo.PlaybackStatus ==
        GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
            };

            TrackChanged?.Invoke(track);
        }
    }
}
