using Amplify.Amp;
using Grpc.Core;

namespace Dummy.Server;

public class DummyAmpService(IHostApplicationLifetime lifetime) : AmpService.AmpServiceBase
{
    public override async Task WatchState(WatchStateRequest request, IServerStreamWriter<WatchStateResponse> responseStream, ServerCallContext context)
    {
        await responseStream.WriteAsync(new WatchStateResponse());
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, lifetime.ApplicationStopping);
        await Task.Delay(Timeout.Infinite, stop.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
