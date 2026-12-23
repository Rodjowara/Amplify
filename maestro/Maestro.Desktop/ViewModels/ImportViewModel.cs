using Maestro.Core.Errors;
using Maestro.Core.Services;
using Qt.Quick;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class ImportViewModel : BaseViewModel
{
    private readonly TrackImporter _importer = GetRequiredService<TrackImporter>();
    private readonly ErrorReporter _errors = GetRequiredService<ErrorReporter>();

    public void ImportFile(string fileUrl) => _errors.Run(() => _importer.ImportAsync(new Uri(fileUrl).LocalPath));
}
