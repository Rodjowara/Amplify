using Maestro.Core.Errors;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class TrackImporter(SettingsManager settings)
{
    public Task<Track> ImportAsync(string path)
    {
        return Task.Run(() => Import(path));
    }

    private Track Import(string path)
    {
        var name = Path.GetFileName(path);
        if (!LocalFileReader.IsSupported(path)) 
            throw new MaestroException(ErrorCode.IMPORT_UnsupportedFormat, new { name });

        var destination = Path.Combine(settings.Current.MusicFolderPath, name);
        if (File.Exists(destination))
            throw new MaestroException(ErrorCode.IMPORT_AlreadyAdded, new { name });

        File.Copy(path, destination);

        // TODO: merge in one
        return LocalFileReader.AddArtUrl(LocalFileReader.ReadTrack(destination)!);
    }
}
