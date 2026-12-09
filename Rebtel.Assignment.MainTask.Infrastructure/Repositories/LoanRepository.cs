using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

public sealed class LoanRepository(AppDbContext context)
    : GenericRepository<Loan>(context), ILoanRepository
{
    public async Task<Loan?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(l => l.Book)
            .Include(l => l.User)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<PagedResult<Loan>> GetLoansAsync(
        Guid? userId,
        Guid? bookId,
        bool? activeOnly,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(l => l.Book)
            .Include(l => l.User)
            .AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(l => l.UserId == userId.Value);
        }

        if (bookId.HasValue)
        {
            query = query.Where(l => l.BookId == bookId.Value);
        }

        if (activeOnly.HasValue)
        {
            query = activeOnly.Value
                ? query.Where(l => l.ReturnedAtUtc == null)
                : query.Where(l => l.ReturnedAtUtc != null);
        }

        var orderedQuery = query.OrderByDescending(l => l.BorrowedAtUtc);
        var totalCount = await orderedQuery.CountAsync(cancellationToken);
        var items = await orderedQuery.Skip(offset).Take(limit).ToListAsync(cancellationToken);
        return new PagedResult<Loan>(items, totalCount);
    }

    public async Task<bool> HasActiveLoanAsync(
        Guid userId,
        Guid bookId,
        CancellationToken cancellationToken = default) =>
        await DbSet
            .AsNoTracking()
            .AnyAsync(
                l => l.UserId == userId && l.BookId == bookId && l.ReturnedAtUtc == null,
                cancellationToken);

    public async Task<IReadOnlyList<Loan>> GetReturnedLoansForUserAsync(
        Guid userId,
        Guid? bookId,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(l => l.Book)
            .Where(l => l.UserId == userId && l.ReturnedAtUtc != null);

        if (bookId.HasValue)
        {
            query = query.Where(l => l.BookId == bookId.Value);
        }

        return await query
            .OrderByDescending(l => l.ReturnedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
