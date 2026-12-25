using System;
using System.Collections.Generic;
using liryc_music.Models;

namespace liryc_music.Core.Lyrics
{
    public class LyricsManager
    {
        private List<LyricLine> _lyrics = new();

        public IReadOnlyList<LyricLine> Lyrics => _lyrics;

        public event Action? LyricsChanged;

        public void SetLyrics(IEnumerable<LyricLine> lyrics)
        {
            _lyrics = new List<LyricLine>(lyrics);

            LyricsChanged?.Invoke();
        }

        public void ClearLyrics()
        {
            _lyrics.Clear();

            LyricsChanged?.Invoke();
        }
    }
}
