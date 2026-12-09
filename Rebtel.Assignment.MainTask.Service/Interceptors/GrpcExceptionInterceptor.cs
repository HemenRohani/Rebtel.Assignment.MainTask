using Grpc.Core;
using Grpc.Core.Interceptors;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Service.Interceptors;

/// <summary>
/// Safety net at the gRPC boundary. Expected failures normally arrive as <c>Result</c> failures
/// and are converted by <see cref="GrpcResultExtensions.ThrowOnFailure{T}"/>; anything that still
/// escapes as a <see cref="DomainException"/> is mapped through the same Error → status table,
/// and everything else becomes <see cref="StatusCode.Internal"/> without leaking details.
/// </summary>
public sealed class GrpcExceptionInterceptor(ILogger<GrpcExceptionInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (DomainException ex)
        {
            logger.LogWarning(ex, "Domain error ({ErrorType}) in gRPC method {Method}", ex.ErrorType, context.Method);
            throw Errors.From(ex).ToRpcException();
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid argument in gRPC method {Method}", context.Method);
            throw Errors.Validation(ex.Message).ToRpcException();
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled, "The operation was cancelled."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in gRPC method {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.Internal, "An unexpected internal server error occurred."));
        }
    }
}
