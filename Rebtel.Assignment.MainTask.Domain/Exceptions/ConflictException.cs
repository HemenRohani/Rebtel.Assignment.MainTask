using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Domain.Exceptions;

public class ConflictException(string message) : DomainException(message)
{
    public override ErrorType ErrorType => ErrorType.Conflict;
}
