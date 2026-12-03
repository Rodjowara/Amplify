using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface ITrackManager
{
    event Action<Track>? TrackAdded;
    event Action<Track>? TrackRemoved;

    void AddAsync();
    void RemoveAsync();
}
