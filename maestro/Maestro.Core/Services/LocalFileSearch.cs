using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

// TODO: track cache?
public class LocalFileSearch(SettingsManager settings) : ITrackSearch
{
    public Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default)
    {
        var path = settings.Current.MusicFolderPath;
        var fileNames = Directory.EnumerateFiles(path);

        var tracks = fileNames.Select(LocalFileReader.ReadTrack)
            .OfType<Track>()
            .Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.Artist.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.Album.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .AsParallel()
            .AsOrdered()
            .Select(LocalFileReader.AddArtUrl);

        return Task.Run(() => tracks.ToList(), ct);
    }
}
