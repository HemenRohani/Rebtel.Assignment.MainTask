using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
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

    public async Task<LoanReadModel?> GetLoanDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        await ProjectToReadModel(DbSet.AsNoTracking().Where(l => l.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<LoanReadModel>> GetLoansAsync(
        Guid? userId,
        Guid? bookId,
        bool? activeOnly,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking();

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

        var totalCount = await query.CountAsync(cancellationToken);

        // Id is the final tiebreaker so paging is deterministic when borrow times collide.
        var page = query
            .OrderByDescending(l => l.BorrowedAtUtc)
            .ThenBy(l => l.Id)
            .Skip(offset)
            .Take(limit);

        var items = await ProjectToReadModel(page).ToListAsync(cancellationToken);

        return new PagedResult<LoanReadModel>(items, totalCount, limit, offset);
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

    public async Task<IReadOnlyList<ReturnedLoanReadModel>> GetReturnedLoansForUserAsync(
        Guid userId,
        Guid? bookId,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Where(l => l.UserId == userId && l.ReturnedAtUtc != null);

        if (bookId.HasValue)
        {
            query = query.Where(l => l.BookId == bookId.Value);
        }

        // Project only the columns the calculation needs instead of loading full Loan + Book rows.
        return await query
            .OrderByDescending(l => l.ReturnedAtUtc)
            .ThenBy(l => l.Id)
            .Select(l => new ReturnedLoanReadModel(
                l.Id,
                l.BookId,
                l.Book.Title,
                l.Book.PageCount,
                l.BorrowedAtUtc,
                l.ReturnedAtUtc!.Value))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<LoanReadModel> ProjectToReadModel(IQueryable<Loan> query) =>
        query.Select(l => new LoanReadModel(
            l.Id,
            l.BookId,
            l.Book.Title,
            l.UserId,
            l.User.FullName,
            l.BorrowedAtUtc,
            l.DueDateUtc,
            l.ReturnedAtUtc));
}
