namespace liryc_music.Integration
{
    public class LyricaBridge
    {
        public string Title { get; set; } = "";
        public string Artist { get; set; } = "";

        public string CurrentLyric { get; set; } = "";
        public string PreviousLyric { get; set; } = "";
        public string NextLyric { get; set; } = "";

        public bool IsPlaying { get; set; }

        public double Position { get; set; }
        public double Duration { get; set; }
    }
}
