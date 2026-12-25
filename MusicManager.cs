using liryc_music.Models;

namespace liryc_music.Core.Music
{
    public class MusicManager
    {
        public TrackInfo? CurrentTrack { get; private set; }

        public event Action<TrackInfo?>? CurrentTrackChanged;

        public void UpdateTrack(TrackInfo? track)
        {
            CurrentTrack = track;

            CurrentTrackChanged?.Invoke(CurrentTrack);
        }
    }
}
