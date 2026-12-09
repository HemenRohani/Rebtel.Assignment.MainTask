using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext context)
    : GenericRepository<User>(context), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailVo = new Email(email);
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailVo, cancellationToken);
    }

    public async Task<PagedResult<User>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default)
    {
        var totalCount = await DbSet.CountAsync(cancellationToken);

        // FullName is not unique: Id is the tiebreaker so pages never overlap or skip rows.
        var items = await DbSet
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return new PagedResult<User>(items, totalCount, limit, offset);
    }

    public async Task<PagedResult<TopBorrowerReadModel>> GetTopBorrowersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        // Group the loans in the window by user once (covered by IX_Loans_BorrowedAtUtc), then join users.
        var userStats = Context.Loans
            .AsNoTracking()
            .Where(l => l.BorrowedAtUtc >= fromUtc && l.BorrowedAtUtc < toUtc)
            .GroupBy(l => l.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                BorrowCount = g.Count(),
                DistinctBooksCount = g.Select(l => l.BookId).Distinct().Count()
            });

        // UserId is a required FK, so every group has a user: count the groups without the join.
        var totalCount = await userStats.CountAsync(cancellationToken);

        // Select the Email value object itself; .Value is read after materialization because
        // member access on a value-converted property cannot be translated to SQL here.
        var rows = await (
                from stats in userStats
                join u in DbSet.AsNoTracking() on stats.UserId equals u.Id
                orderby stats.BorrowCount descending, stats.DistinctBooksCount descending, u.FullName, u.Id
                select new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    stats.BorrowCount,
                    stats.DistinctBooksCount
                })
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new TopBorrowerReadModel(
                r.Id,
                r.FullName,
                r.Email.Value,
                r.BorrowCount,
                r.DistinctBooksCount))
            .ToList();

        return new PagedResult<TopBorrowerReadModel>(items, totalCount, limit, offset);
    }
}
