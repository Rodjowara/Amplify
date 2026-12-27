using Maestro.Core.Models;
using SkiaSharp;
using TagLib;

namespace Maestro.Core.Services;

internal static class LocalFileReader
{
    private const int MaxArtSize = 128;
    private const int JpegQuality = 85;

    public static bool IsSupported(string path)
    {
        return ReadTrack(path) is not null;
    }

    public static Track? ReadTrack(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            if (file.Properties?.MediaTypes != MediaTypes.Audio) return null;

            var tag = file.Tag;
            var title = string.IsNullOrWhiteSpace(tag.Title) 
                ? Path.GetFileNameWithoutExtension(path) 
                : tag.Title;

            return new Track(path, title, new Uri(path))
            {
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

    public static Track AddArtUrl(Track track)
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
