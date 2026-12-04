using Maestro.Core.Errors;

namespace Maestro.Desktop.Utils;

public class Throttle
{
    private readonly TimeSpan _interval;
    private readonly Func<Task> _action;
    private bool _pending;
    private bool _running;

    public Throttle(Func<Task> action) : this(action, TimeSpan.FromMilliseconds(30))
    {

    }

    public Throttle(Func<Task> action, TimeSpan interval)
    {
        _interval = interval;
        _action = action;
    }

    public void Execute() => _ = ExecuteAsync();

    private async Task ExecuteAsync(CancellationToken ct = default)
    {
        _pending = true;
        if (_running) return;

        _running = true;

        try
        {
            do
            {
                _pending = false;

                var wait = Task.Delay(_interval, ct);

                await _action();
                await wait;

            } while (_pending);
        }
        catch (Exception) { }
        finally
        {
            _running = false;
        }
    }
}
