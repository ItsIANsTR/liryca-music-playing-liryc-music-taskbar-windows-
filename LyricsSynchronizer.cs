
using System;
using System.Collections.Generic;
using liryc_music.Models;

namespace liryc_music.Core.Lyrics
{
    public class LyricsSynchronizer
    {
        public int GetCurrentIndex(
            IReadOnlyList<LyricLine> lyrics,
            TimeSpan position)
        {
            if (lyrics.Count == 0)
                return -1;

            int currentIndex = -1;

            for (int i = 0; i < lyrics.Count; i++)
            {
                if (lyrics[i].Timestamp <= position)
                {
                    currentIndex = i;
                }
                else
                {
                    break;
                }
            }

            return currentIndex;
        }
    }
}
