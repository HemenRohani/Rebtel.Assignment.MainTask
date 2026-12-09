using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

public sealed class DomainValidationException(string message) : DomainException(message)
{
    public override ErrorType ErrorType => ErrorType.Validation;
}
