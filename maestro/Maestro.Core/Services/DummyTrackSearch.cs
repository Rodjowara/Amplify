using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class DummyTrackSearch : ITrackSearch
{
    private static readonly List<Track> Tracks =
    [
        CreateTrack("Night Drive", "Kelora", "City Lights", 204),
        CreateTrack("Glass Room", "Kelora", "City Lights", 195),
        CreateTrack("Analog Sunrise", "Fieldtone", "Morning Signals", 242),
        CreateTrack("Static Bloom", "Voss & Rai", "Interference", 177),
        CreateTrack("Low Tide", "Marren", "Shoreline", 221),
        CreateTrack("Paper Satellites", "Fieldtone", "Morning Signals", 263),
        CreateTrack("Afterglow", "Marren", "Shoreline", 188),
        CreateTrack("Neon Rain", "Voss & Rai", "Interference", 236),
    ];

    public Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default) =>
        Task.FromResult(Tracks.Where(track => Matches(track, query)).Take(limit).ToList());

    private static bool Matches(Track track, string query) =>
        track.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || track.Artist.Contains(query, StringComparison.OrdinalIgnoreCase)
        || track.Album.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static Track CreateTrack(string title, string artist, string album, int seconds) =>
        new($"dummy-{title}", title, new Uri("spotify:track:dummy"))
        {
            Artist = artist,
            Album = album,
            Duration = TimeSpan.FromSeconds(seconds),
        };
}
