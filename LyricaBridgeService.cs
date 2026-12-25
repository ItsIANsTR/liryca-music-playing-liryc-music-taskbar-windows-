
using System.Text.Json;

namespace liryc_music.Integration
{
    public class LyricaBridgeService
    {
        private readonly LyricaBridge _bridge = new();

        public void UpdateTrack(
            string title,
            string artist,
            bool isPlaying,
            double position,
            double duration)
        {
            _bridge.Title = title;
            _bridge.Artist = artist;
            _bridge.IsPlaying = isPlaying;
            _bridge.Position = position;
            _bridge.Duration = duration;
        }

        public void UpdateLyrics(
            string previous,
            string current,
            string next)
        {
            _bridge.PreviousLyric = previous;
            _bridge.CurrentLyric = current;
            _bridge.NextLyric = next;
        }

        public string GetJson()
        {
            return JsonSerializer.Serialize(_bridge);
        }
    }
}
