using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext context)
    : GenericRepository<User>(context), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailVo = new Domain.ValueObjects.Email(email);
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailVo, cancellationToken);
    }

    public async Task<PagedResult<User>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().OrderBy(u => u.FullName);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(offset).Take(limit).ToListAsync(cancellationToken);
        return new PagedResult<User>(items, totalCount);
    }

    public async Task<PagedResult<TopBorrowerReadModel>> GetTopBorrowersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        // Group loans in the window by UserId, then join to Users.
        // Single pass over the index on BorrowedAtUtc — no correlated subqueries.
        var grouped = Context.Loans
            .AsNoTracking()
            .Where(l => l.BorrowedAtUtc >= fromUtc && l.BorrowedAtUtc < toUtc)
            .GroupBy(l => l.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                BorrowCount = g.Count(),
                DistinctBooksCount = g.Select(l => l.BookId).Distinct().Count()
            });

        var ordered = grouped
            .Join(DbSet.AsNoTracking(),
                g => g.UserId,
                u => u.Id,
                (g, u) => new
                {
                    u.Id,
                    u.FullName,
                    Email = u.Email.Value,
                    g.BorrowCount,
                    g.DistinctBooksCount
                })
            .OrderByDescending(x => x.BorrowCount)
            .ThenByDescending(x => x.DistinctBooksCount)
            .ThenBy(x => x.FullName);

        var totalCount = await ordered.CountAsync(cancellationToken);

        var rows = await ordered
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new TopBorrowerReadModel(
                r.Id,
                r.FullName,
                r.Email,
                r.BorrowCount,
                r.DistinctBooksCount))
            .ToList();

        return new PagedResult<TopBorrowerReadModel>(items, totalCount);
    }
}
