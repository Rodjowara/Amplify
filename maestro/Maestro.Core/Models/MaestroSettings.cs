namespace Maestro.Core.Models;

public class MaestroSettings
{
    public string MusicFolderPath { get; internal set; }

    public MaestroSettings()
    {
        MusicFolderPath = Path.Combine(AppContext.BaseDirectory, "Music");
    }
}
