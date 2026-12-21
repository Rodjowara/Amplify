using Maestro.Core.Models;

namespace Maestro.Core.Interfaces;

public interface IPlaybackManager
{
    event Action<Track?>? TrackChanged;
    event Action<bool>? PlayingChanged;

    Track? Current { get; }
    bool Shuffle { get; set; }
    RepeatMode Repeat { get; set; }

    Task PlayAsync();
    Task PlayAsync(Track track);
    Task PauseAsync();
    Task NextAsync();
    Task PreviousAsync();
}
