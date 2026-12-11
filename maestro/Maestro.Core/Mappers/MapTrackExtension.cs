using Amplify.Amp;
using Maestro.Core.Models;

namespace Maestro.Core.Mappers;

internal static class MapTrackExtension
{
    public static TrackDto ToTrackDto(this Track track)
    {
        return new TrackDto
        {
            Title = track.Title,
            Artist = track.Artist,
            ArtUrl = track.ArtUrl
        };
    }
}
