namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

public sealed class NotFoundException(string message) : DomainException(message);
