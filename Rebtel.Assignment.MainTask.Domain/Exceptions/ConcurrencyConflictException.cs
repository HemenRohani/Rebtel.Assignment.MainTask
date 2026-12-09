namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

/// <summary>
/// Raised when an optimistic-concurrency check fails because another request
/// changed the same row first. Callers may safely retry the whole operation.
/// </summary>
public sealed class ConcurrencyConflictException(string message) : ConflictException(message);
