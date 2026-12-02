using Maestro.Core.Models;
using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Services;
using Maestro.Desktop;
using Maestro.Desktop.ViewModels;
using Maestro.Core.Services.Playback;
using Maestro.Core.Services.Snapcast;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Qt.Quick;

// SERVICES
var services = new ServiceCollection();
services.AddLogging(builder => builder.AddDebug());
services.AddSingleton<ErrorReporter>();
services.AddSingleton<IAmpManager, AmpManager>();

services.AddSingleton<LocalFileSource>();

services.AddSingleton<SnapcastStreamOptions>();
services.AddSingleton<SnapcastOptions>();
services.AddSingleton<SnapcastServer>();

services.AddSingleton<SpotifyConnection>();
services.AddSingleton<ITrackSearch, SpotifyTrackSearch>();
//services.AddSingleton<ITrackSearch, DummyTrackSearch>();

await using var provider = services.BuildServiceProvider();
MaestroServices.ServiceProvider = provider;

var errors = provider.GetRequiredService<ErrorReporter>();
TaskScheduler.UnobservedTaskException += (_, args) =>
{
    errors.ShowErrorPage(args.Exception);
    args.SetObserved();
};

// QML
Qml.LoadFromRootModule("Main");
provider.GetRequiredService<SnapcastServer>().Start();
Qml.WaitForExit();
