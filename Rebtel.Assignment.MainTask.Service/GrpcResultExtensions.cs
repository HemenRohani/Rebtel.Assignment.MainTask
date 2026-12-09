using Grpc.Core;
using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Service;

/// <summary>
/// Maps domain Error objects to gRPC RpcExceptions for clean Service-layer error translation.
/// </summary>
public static class GrpcResultExtensions
{
    /// <summary>
    /// Throws an RpcException if the result is a failure, otherwise returns the success value.
    /// </summary>
    public static T ThrowOnFailure<T>(this Result<T> result)
    {
        if (result.IsFailure)
            throw result.Error.ToRpcException();
        return result.Value;
    }

    /// <summary>
    /// Maps a domain Error to a gRPC RpcException.
    /// </summary>
    public static RpcException ToRpcException(this Error error)
    {
        var status = error.Type switch
        {
            ErrorType.NotFound => new Status(StatusCode.NotFound, error.Message),
            ErrorType.Validation => new Status(StatusCode.InvalidArgument, error.Message),
            ErrorType.Conflict => new Status(StatusCode.FailedPrecondition, error.Message),
            ErrorType.Unauthorized => new Status(StatusCode.Unauthenticated, error.Message),
            ErrorType.Internal => new Status(StatusCode.Internal, error.Message),
            _ => new Status(StatusCode.Internal, error.Message)
        };

        return new RpcException(status);
    }
}