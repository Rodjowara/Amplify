using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class LocalFileSearch : ITrackSearch
{
    private static readonly string[] AudioExtensions = [".mp3", ".flac", ".wav", ".ogg", ".m4a"];

    private static readonly string LibraryFolder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Library")).FullName;

    public Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default) =>
        Task.Run(() => Directory.EnumerateFiles(LibraryFolder)
            .Where(IsAudioFile)
            .Select(ReadTrack)
            .Where(track => Matches(track, query))
            .Take(limit)
            .ToList(), ct);

    public static Task AddFileAsync(string path) => Task.Run(() =>
    {
        if (IsAudioFile(path))
            File.Copy(path, Path.Combine(LibraryFolder, Path.GetFileName(path)));
    });

    private static bool IsAudioFile(string path) =>
        AudioExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private static bool Matches(Track track, string query) =>
        track.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || track.Artist.Contains(query, StringComparison.OrdinalIgnoreCase)
        || track.Album.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static Track ReadTrack(string path)
    {
        var track = Track.FromFile(path);
        try
        {
            using var tagFile = TagLib.File.Create(path);
            var tag = tagFile.Tag;
            return track with
            {
                Title = string.IsNullOrWhiteSpace(tag.Title) ? track.Title : tag.Title,
                Artist = tag.JoinedPerformers ?? "",
                Album = tag.Album ?? "",
                Duration = tagFile.Properties.Duration,
                ArtUrl = ToDataUrl(tag.Pictures.FirstOrDefault()),
            };
        }
        catch (Exception exception) when (exception is TagLib.CorruptFileException or TagLib.UnsupportedFormatException)
        {
            return track;
        }
    }

    private static string ToDataUrl(TagLib.IPicture? picture) =>
        picture is null ? "" : $"data:{picture.MimeType};base64,{Convert.ToBase64String(picture.Data.Data)}";
}
