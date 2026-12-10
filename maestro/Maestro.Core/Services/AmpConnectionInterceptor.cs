using Grpc.Core;
using Grpc.Core.Interceptors;
using Maestro.Core.Errors;

namespace Maestro.Core.Services;

public class AmpConnectionInterceptor : Interceptor
{
    private readonly string _host;

    public AmpConnectionInterceptor(string host)
    {
        _host = host;
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(TRequest request, ClientInterceptorContext<TRequest, TResponse> context, AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        var call = continuation(request, context);

        return new AsyncUnaryCall<TResponse>(
            HandleResponseAsync(call.ResponseAsync),
            call.ResponseHeadersAsync,
            call.GetStatus,
            call.GetTrailers,
            call.Dispose);
    }

    public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest, TResponse>(ClientInterceptorContext<TRequest, TResponse> context, AsyncClientStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        var call = continuation(context);

        return new AsyncClientStreamingCall<TRequest, TResponse>(
              new HandleWriteStream<TRequest>(call.RequestStream, this),
              HandleResponseAsync(call.ResponseAsync),
              call.ResponseHeadersAsync,
              call.GetStatus,
              call.GetTrailers,
              call.Dispose);
    }

    public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest, TResponse>(TRequest request, ClientInterceptorContext<TRequest, TResponse> context, AsyncServerStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        var call = continuation(request, context);

        return new AsyncServerStreamingCall<TResponse>(
            new HandleReadStream<TResponse>(call.ResponseStream, this),
            call.ResponseHeadersAsync,
            call.GetStatus,
            call.GetTrailers,
            call.Dispose);
    }

    public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest, TResponse>(ClientInterceptorContext<TRequest, TResponse> context, AsyncDuplexStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        var call = continuation(context);

        return new AsyncDuplexStreamingCall<TRequest, TResponse>(
            new HandleWriteStream<TRequest>(call.RequestStream, this),
            new HandleReadStream<TResponse>(call.ResponseStream, this),
            call.ResponseHeadersAsync,
            call.GetStatus,
            call.GetTrailers,
            call.Dispose);
    }

    public override TResponse BlockingUnaryCall<TRequest, TResponse>(TRequest request, ClientInterceptorContext<TRequest, TResponse> context, BlockingUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        try
        {
            return continuation(request, context);
        }
        catch (RpcException ex) when (ex.StatusCode != StatusCode.Cancelled)
        {
            throw new MaestroException(ex, new { amp = _host, message = ex.Status.Detail });
        }
    }

    private async Task<TResponse> HandleResponseAsync<TResponse>(Task<TResponse> responseAsync)
    {
        try
        {
            return await responseAsync;
        }
        catch (RpcException ex)
        {
            throw new MaestroException(ex, new { amp = _host, message = ex.Status.Detail });
        }
    }

    private async Task HandleResponseAsync(Task responseAsync)
    {
        try
        {
            await responseAsync;
        }
        catch (RpcException ex)
        {
            throw new MaestroException(ex, new { amp = _host, message = ex.Status.Detail });
        }
    }

    private class HandleReadStream<T>(IAsyncStreamReader<T> stream, AmpConnectionInterceptor interceptor) : IAsyncStreamReader<T>
    {
        public T Current => stream.Current;

        public Task<bool> MoveNext(CancellationToken cancellationToken)
            => interceptor.HandleResponseAsync(stream.MoveNext(cancellationToken));
    }

    private class HandleWriteStream<T>(IClientStreamWriter<T> stream, AmpConnectionInterceptor interceptor) : IClientStreamWriter<T>
    {
        public WriteOptions? WriteOptions
        {
            get => stream.WriteOptions;
            set => stream.WriteOptions = value;
        }

        public Task WriteAsync(T message)
              => interceptor.HandleResponseAsync(stream.WriteAsync(message));

        public Task CompleteAsync()
              => interceptor.HandleResponseAsync(stream.CompleteAsync());
    }
}
