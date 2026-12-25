using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using liryc_music.Models;

namespace liryc_music.Services
{
    public class OnlineLyricsService
    {
        private static readonly HttpClient _httpClient = new();

        private static readonly Regex _lrcPattern = new(
            @"\[(\d{2,}):(\d{2})(?:\.(\d{1,3}))?\]\s*(.*)",
            RegexOptions.Compiled
        );

        static OnlineLyricsService()
        {
            _httpClient.DefaultRequestHeaders.Add(
                "X-User-Agent",
                "LyricaDesktop/0.1.0"
            );
        }

        public async Task<IReadOnlyList<LyricLine>> GetLyricsAsync(
            TrackInfo track,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(track.Title) ||
                string.IsNullOrWhiteSpace(track.Artist))
            {
                return Array.Empty<LyricLine>();
            }

            var parameters =
                $"track_name={Uri.EscapeDataString(track.Title)}" +
                $"&artist_name={Uri.EscapeDataString(track.Artist)}";

            if (!string.IsNullOrWhiteSpace(track.Album))
            {
                parameters +=
                    $"&album_name={Uri.EscapeDataString(track.Album)}";
            }

            if (track.Duration.TotalSeconds > 0)
            {
                parameters +=
                    $"&duration={Math.Round(track.Duration.TotalSeconds)}";
            }

            var url = $"https://lrclib.net/api/get?{parameters}";

            using var response = await _httpClient.GetAsync(
                url,
                cancellationToken
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
                return Array.Empty<LyricLine>();

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(
                cancellationToken
            );

            var result = JsonSerializer.Deserialize<LyricsResponse>(json);

            if (string.IsNullOrWhiteSpace(result?.SyncedLyrics))
                return Array.Empty<LyricLine>();

            return ParseLrc(result.SyncedLyrics);
        }

        private static List<LyricLine> ParseLrc(string lrc)
        {
            var lyrics = new List<LyricLine>();

            foreach (var line in lrc.Split('\n'))
            {
                var match = _lrcPattern.Match(line.Trim());

                if (!match.Success)
                    continue;

                int minutes = int.Parse(match.Groups[1].Value);
                int seconds = int.Parse(match.Groups[2].Value);

                string fraction = match.Groups[3].Value.PadRight(3, '0');

                int milliseconds = string.IsNullOrEmpty(fraction)
                    ? 0
                    : int.Parse(fraction);

                var timestamp = new TimeSpan(
                    0,
                    0,
                    minutes,
                    seconds,
                    milliseconds
                );

                string text = match.Groups[4].Value.Trim();

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                lyrics.Add(new LyricLine
                {
                    Timestamp = timestamp,
                    Text = text
                });
            }

            lyrics.Sort((a, b) =>
                a.Timestamp.CompareTo(b.Timestamp));

            return lyrics;
        }

        private class LyricsResponse
        {
            [JsonPropertyName("syncedLyrics")]
            public string? SyncedLyrics { get; set; }
        }
    }
}
