using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface ITrackManager
{
    event Action<Track>? TrackAdded;
    event Action<Track, int>? TrackRemoved;

    Task<List<Track>> GetListAsync();
    Task AddAsync(Track track);
    Task RemoveAsync(string id);
    Task<Track?> GetNextAsync(string currentId);
}
