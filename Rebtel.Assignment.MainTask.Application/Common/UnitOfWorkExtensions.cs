using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.Interfaces;

namespace Rebtel.Assignment.MainTask.Application.Common;

public static class UnitOfWorkExtensions
{
    /// <summary>
    /// Saves changes and converts persistence-level business failures (unique-key
    /// violations, optimistic-concurrency conflicts) into an <see cref="Error"/>,
    /// so commands return them as results like any other expected failure.
    /// </summary>
    public static async Task<Error?> TrySaveChangesAsync(this IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DomainException ex)
        {
            return Errors.From(ex);
        }
    }
}
