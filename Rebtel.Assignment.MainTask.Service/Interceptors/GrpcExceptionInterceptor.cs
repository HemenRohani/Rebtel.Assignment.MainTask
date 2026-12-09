using Grpc.Core;
using Grpc.Core.Interceptors;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Service.Interceptors;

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
        catch (NotFoundException ex)
        {
            logger.LogWarning(ex, "Resource not found in gRPC method {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
        catch (ConflictException ex)
        {
            logger.LogWarning(ex, "Conflict in gRPC method {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.FailedPrecondition, ex.Message));
        }
        catch (DomainValidationException ex)
        {
            logger.LogWarning(ex, "Validation error in gRPC method {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid argument in gRPC method {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (OperationCanceledException)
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
