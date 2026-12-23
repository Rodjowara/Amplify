using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using TagLib;

namespace Maestro.Core.Services;

public class LocalFileSearch(SettingsManager settings) : ITrackSearch
{
    public Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default)
    {
        var path = settings.Current.MusicFolderPath;
        var fileNames = Directory.EnumerateFiles(path);

        var tracks = fileNames.Select(ReadTrack)
            .OfType<Track>()
            .Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(limit);

        return Task.Run(() => tracks.ToList(), ct);
    }

    private static Track? ReadTrack(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            if (file.Properties?.MediaTypes != MediaTypes.Audio) return null;

            return Track.FromFile(path) with
            {
                Duration = file.Properties.Duration
            };
        }
        catch(Exception)
        {
            return null;
        }
    }
}
