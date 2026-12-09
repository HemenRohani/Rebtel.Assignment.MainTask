using Grpc.Core;
using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Service;

/// <summary>
/// The single mapping from domain <see cref="ErrorType"/> to gRPC <see cref="StatusCode"/>.
/// Both handler results (<see cref="ThrowOnFailure{T}"/>) and stray domain exceptions
/// (<c>GrpcExceptionInterceptor</c>) go through <see cref="ToRpcException"/>.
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

    public static StatusCode ToStatusCode(this ErrorType errorType) => errorType switch
    {
        ErrorType.NotFound => StatusCode.NotFound,
        ErrorType.Validation => StatusCode.InvalidArgument,
        ErrorType.Conflict => StatusCode.FailedPrecondition,
        ErrorType.Unauthorized => StatusCode.Unauthenticated,
        _ => StatusCode.Internal
    };

    /// <summary>
    /// Maps a domain Error to a gRPC RpcException.
    /// </summary>
    public static RpcException ToRpcException(this Error error) =>
        new(new Status(error.Type.ToStatusCode(), error.Message));
}
