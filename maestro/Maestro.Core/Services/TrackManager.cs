using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class TrackManager : ITrackManager
{
    public event Action<Track> TrackAdded;
    public event Action<Track> TrackRemoved;

    public void AddAsync()
    {
        throw new NotImplementedException();
    }

    public void RemoveAsync()
    {
        throw new NotImplementedException();
    }
}
