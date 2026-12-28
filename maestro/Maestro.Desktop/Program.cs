using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Services;
using Maestro.Core.Services.Playback;
using Maestro.Core.Services.Snapcast;
using Maestro.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Qt.Quick;

// SERVICES
var builder = Host.CreateApplicationBuilder(args);
var services = builder.Services;

services.AddSingleton<ErrorReporter>();
services.AddSingleton<SettingsManager>();

services.AddSingleton<IAmpManager, AmpManager>();
services.AddSingleton<ITrackManager, TrackManager>();
services.AddSingleton<TrackImporter>();

services.AddSingleton<IPlaybackSource, LocalFileSource>();
services.AddSingleton<IPlaybackManager, PlaybackManager>();

services.AddSingleton<SnapcastOptions>();
services.AddSingleton<SnapcastServer>();
services.AddHostedService(provider => provider.GetRequiredService<SnapcastServer>());

services.AddSingleton<SpotifyConnection>();
services.AddSingleton<ITrackSearch, LocalFileSearch>();
//services.AddSingleton<ITrackSearch, SpotifyTrackSearch>();
//services.AddSingleton<ITrackSearch, DummyTrackSearch>();

using var host = builder.Build();
MaestroServices.ServiceProvider = host.Services;

var errors = host.Services.GetRequiredService<ErrorReporter>();
TaskScheduler.UnobservedTaskException += (_, args) =>
{
    errors.ShowErrorPage(args.Exception);
    args.SetObserved();
};

// QML
Qml.LoadFromRootModule("Main");
host.Start();
Qml.WaitForExit();
await host.StopAsync();
