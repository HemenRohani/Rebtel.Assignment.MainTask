namespace Rebtel.Assignment.MainTask.Domain.Common;

/// <summary>
/// Represents an error that occurred during an operation.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type);

/// <summary>
/// Categorizes errors to enable mapping to HTTP/gRPC status codes.
/// </summary>
public enum ErrorType
{
    NotFound,
    Validation,
    Conflict,
    Unauthorized,
    Internal
}