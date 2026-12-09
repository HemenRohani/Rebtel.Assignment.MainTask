using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

/// <summary>
/// Base type for expected business failures raised by entities and value objects.
/// Each subtype declares its <see cref="ErrorType"/>, so the mapping to transport
/// status codes lives in exactly one place (the ErrorType → status table).
/// </summary>
public abstract class DomainException(string message) : Exception(message)
{
    public abstract ErrorType ErrorType { get; }
}
