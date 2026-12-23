using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using SkiaSharp;
using TagLib;

namespace Maestro.Core.Services;

// TODO: track cache?
public class LocalFileSearch(SettingsManager settings) : ITrackSearch
{
    private const int MaxArtSize = 128;
    private const int JpegQuality = 85;

    public Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default)
    {
        var path = settings.Current.MusicFolderPath;
        var fileNames = Directory.EnumerateFiles(path);

        var tracks = fileNames.Select(GetTrack)
            .OfType<Track>()
            .Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.Artist.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.Album.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .AsParallel()
            .AsOrdered()
            .Select(AddArtUrl);

        return Task.Run(() => tracks.ToList(), ct);
    }

    // TODO: seperate class if more services need this
    private static Track? GetTrack(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            if (file.Properties?.MediaTypes != MediaTypes.Audio) return null;

            var track = Track.FromFile(path);
            var tag = file.Tag;

            return track with
            {
                Title = string.IsNullOrWhiteSpace(file.Tag.Title) ? track.Title : file.Tag.Title,
                Artist = tag.JoinedPerformers ?? "",
                Album = tag.Album ?? "",
                Duration = file.Properties.Duration
            };
        }
        catch(Exception)
        {
            return null;
        }
    }

    private static Track AddArtUrl(Track track)
    {
        try
        {
            using var file = TagLib.File.Create(track.Location.LocalPath);
            var picture = file.Tag.Pictures.FirstOrDefault();

            using var original = picture is null ? null : SKBitmap.Decode(picture.Data.Data);
            if (original is null) return track;

            var scale = Math.Min(1.0f, (float)MaxArtSize / Math.Max(original.Width, original.Height));
            var size = new SKImageInfo(
                Math.Max(1, (int)(original.Width * scale)),
                Math.Max(1, (int)(original.Height * scale)));

            using var resized = original.Resize(size, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            using var jpeg = resized.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);

            return track with { ArtUrl = $"data:image/jpeg;base64,{Convert.ToBase64String(jpeg.ToArray())}" };
        }
        catch(Exception)
        {
            return track;
        }
    }
}
