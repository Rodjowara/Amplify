using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class SettingsManager
{
    public MaestroSettings Current { get; } = new();

    public SettingsManager()
    {
        Directory.CreateDirectory(Current.MusicFolderPath);
    }

    public Task SetMusicFolderAsync(string path)
    {
        Current.MusicFolderPath = path;
        return Task.CompletedTask;
    }
}
