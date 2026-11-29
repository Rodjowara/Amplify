using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface ITrackSearch
{
    Task<List<Track>> SearchTracksAsync(string query, int limit, CancellationToken ct = default);
}
