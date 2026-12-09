using Grpc.Core;
using Grpc.Core.Interceptors;

namespace Rebtel.Assignment.MainTask.WebApi.Interceptors;

/// <summary>
/// Adds a default deadline to every outgoing gRPC call so a stuck service
/// does not tie up WebApi requests indefinitely.
/// </summary>
public sealed class GrpcDeadlineInterceptor : Interceptor
{
    private readonly TimeSpan _timeout;

    public GrpcDeadlineInterceptor(TimeSpan timeout)
    {
        _timeout = timeout;
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        var deadline = DateTime.UtcNow.Add(_timeout);
        context = new ClientInterceptorContext<TRequest, TResponse>(
            context.Method,
            context.Host,
            context.Options.WithDeadline(deadline));
        return continuation(request, context);
    }
}
