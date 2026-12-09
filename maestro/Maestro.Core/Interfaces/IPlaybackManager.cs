using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface IPlaybackManager
{
    event Action<Track?>? TrackChanged;
    event Action<bool>? PlayingChanged;

    Task TogglePlayingAsync();
    Task PlayAsync(Track track);
}
