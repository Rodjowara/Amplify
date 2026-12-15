using Qt.Quick;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class SettingsViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private string _musicFolder = "";

    public string MusicFolder
    {
        get => _musicFolder;
        private set { if (_musicFolder == value) return; _musicFolder = value; OnPropertyChanged(); }
    }

    public void SetMusicFolder(string folderUrl)
    {
        // TODO: Dorijan
        MusicFolder = new Uri(folderUrl).LocalPath;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
