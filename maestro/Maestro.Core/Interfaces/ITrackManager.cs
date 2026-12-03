using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface ITrackManager
{
    event Action<Track>? TrackAdded;
    event Action<Track>? TrackRemoved;

    Task<Track?> GetAsync(string id);
    Task AddAsync(Track track);
    Task RemoveAsync(string id);
}
