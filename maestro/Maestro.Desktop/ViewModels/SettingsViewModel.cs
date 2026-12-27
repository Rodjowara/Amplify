using Maestro.Core.Errors;
using Maestro.Core.Services;
using Qt.Quick;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class SettingsViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly SettingsManager _settings;
    private readonly ErrorReporter _errors;

    public SettingsViewModel()
    {
        _settings = GetRequiredService<SettingsManager>();
        _errors = GetRequiredService<ErrorReporter>();
    }

    public string MusicFolder => _settings.Current.MusicFolderPath;

    public void SetMusicFolder(string folderUrl) => _errors.Run(async () =>
    {
        var path = new Uri(folderUrl).LocalPath;
        await _settings.SetMusicFolderAsync(path);
        OnPropertyChanged(nameof(MusicFolder));
    });

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
