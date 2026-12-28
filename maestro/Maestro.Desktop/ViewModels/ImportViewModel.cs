using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Services;
using Qt.Quick;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class ImportViewModel : BaseViewModel
{
    private readonly TrackImporter _importer = GetRequiredService<TrackImporter>();
    private readonly ITrackManager _trackManager = GetRequiredService<ITrackManager>();
    private readonly ErrorReporter _errors = GetRequiredService<ErrorReporter>();

    public void ImportFile(string fileUrl) => _errors.Run(async () =>
    {
        var track = await _importer.ImportAsync(new Uri(fileUrl).LocalPath);
        await _trackManager.AddAsync(track);
    });
}
