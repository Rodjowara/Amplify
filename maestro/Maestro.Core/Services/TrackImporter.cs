namespace Maestro.Core.Services;

public class TrackImporter(SettingsManager settings)
{
    public Task ImportAsync(string path)
    {
        var destination = Path.Combine(settings.Current.MusicFolderPath, Path.GetFileName(path));
        return Task.Run(() => File.Copy(path, destination));
    }
}
