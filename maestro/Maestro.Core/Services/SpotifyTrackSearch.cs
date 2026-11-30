using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using SpotifyAPI.Web;

namespace Maestro.Core.Services;

public class SpotifyTrackSearch(SpotifyConnection connection) : ITrackSearch
{
    // Spotify apps in development mode return at most 10 search results.
    private const int MaxDevSearchLimit = 10;

    public async Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default)
    {
        try
        {
            var request = new SearchRequest(SearchRequest.Types.Track, query)
            {
                Limit = Math.Min(MaxDevSearchLimit, limit),
            };

            var response = await connection.Client.Search.Item(request, ct);

            return response.Tracks.Items?
                .Select(x => new Track(x.Id, x.Name, new Uri(x.Uri))
                {
                    Artist = string.Join(", ", x.Artists.Select(artist => artist.Name)),
                    Album = x.Album.Name,
                    Duration = TimeSpan.FromMilliseconds(x.DurationMs),
                    ArtUrl = x.Album.Images.MinBy(image => image.Width)?.Url ?? "",
                })
                .ToList() ?? [];
        }
        catch (APIUnauthorizedException ex)
        {
            connection.Disconnect();
            throw new MaestroException(ErrorCode.SPOTIFY_NotConnected, inner: ex);
        }
        catch (Exception ex)
        {
            throw new MaestroException(ErrorCode.SPOTIFY_Unexpected, new { message = ex.Message }, ex);
        }
    }
}
