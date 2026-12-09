namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

public sealed class DomainValidationException(string message) : DomainException(message);
