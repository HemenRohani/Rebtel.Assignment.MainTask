namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

public sealed class ConflictException(string message) : DomainException(message);
