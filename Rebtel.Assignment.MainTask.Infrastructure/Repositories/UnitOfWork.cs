using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.Interfaces;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("The data was modified by another request. Please reload and try again.");
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException("A record with the same unique key already exists.");
        }
    }

    public void DiscardChanges() => context.ChangeTracker.Clear();

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);
}
