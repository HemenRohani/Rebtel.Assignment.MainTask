using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

public sealed class BookRepository(AppDbContext context)
    : GenericRepository<Book>(context), IBookRepository
{

    public async Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var isbnVo = new Domain.ValueObjects.Isbn(isbn);
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Isbn == isbnVo, cancellationToken);
    }

    public async Task<PagedResult<Book>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().OrderBy(b => b.Title);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(offset).Take(limit).ToListAsync(cancellationToken);
        return new PagedResult<Book>(items, totalCount);
    }

    public async Task<PagedResult<MostBorrowedBookReadModel>> GetMostBorrowedBooksAsync(
        int limit,
        int offset,
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        var loansQuery = Context.Loans.AsNoTracking();

        if (fromUtc.HasValue)
        {
            loansQuery = loansQuery.Where(l => l.BorrowedAtUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            loansQuery = loansQuery.Where(l => l.BorrowedAtUtc < toUtc.Value);
        }

        var bookStatsQuery = loansQuery
            .GroupBy(l => l.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                TotalBorrows = g.Count(),
                ActiveBorrows = g.Sum(l => l.ReturnedAtUtc == null ? 1 : 0)
            });

        var baseQuery = (
            from stats in bookStatsQuery
            join b in DbSet.AsNoTracking() on stats.BookId equals b.Id
            orderby stats.TotalBorrows descending, stats.ActiveBorrows descending, b.Title
            select new
            {
                b.Id,
                b.Title,
                b.Author,
                b.Isbn,
                b.PageCount,
                b.TotalCopies,
                b.AvailableCopies,
                stats.TotalBorrows,
                stats.ActiveBorrows
            });

        // Count on the grouped stats alone — BookId is a required FK, so every row has a book
        var totalCount = await bookStatsQuery.CountAsync(cancellationToken);

        var rows = await baseQuery
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new MostBorrowedBookReadModel(
                r.Id,
                r.Title,
                r.Author,
                r.Isbn.Value,
                r.PageCount,
                r.TotalCopies,
                r.AvailableCopies,
                r.TotalBorrows,
                r.ActiveBorrows))
            .ToList();

        return new PagedResult<MostBorrowedBookReadModel>(items, totalCount);
    }

    public async Task<PagedResult<AlsoBorrowedBookReadModel>> GetAlsoBorrowedBooksAsync(
        Guid bookId,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        // Get all loans by users who also borrowed the given book, grouped by BookId.
        // Single pass over Loans, no correlated subqueries.
        var coBorrowerIds = Context.Loans
            .AsNoTracking()
            .Where(l => l.BookId == bookId)
            .Select(l => l.UserId)
            .Distinct();

        var grouped = Context.Loans
            .AsNoTracking()
            .Where(l => l.BookId != bookId && coBorrowerIds.Contains(l.UserId))
            .GroupBy(l => l.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                CoBorrowerCount = g.Select(l => l.UserId).Distinct().Count(),
                TotalBorrowsByCoBorrowers = g.Count()
            });

        var ordered = grouped
            .Join(DbSet.AsNoTracking(),
                g => g.BookId,
                b => b.Id,
                (g, b) => new
                {
                    b.Id,
                    b.Title,
                    b.Author,
                    b.Isbn,
                    g.CoBorrowerCount,
                    g.TotalBorrowsByCoBorrowers
                })
            .OrderByDescending(x => x.CoBorrowerCount)
            .ThenByDescending(x => x.TotalBorrowsByCoBorrowers)
            .ThenBy(x => x.Title);

        var totalCount = await ordered.CountAsync(cancellationToken);

        var rows = await ordered
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new AlsoBorrowedBookReadModel(
                r.Id,
                r.Title,
                r.Author,
                r.Isbn.Value,
                r.CoBorrowerCount,
                r.TotalBorrowsByCoBorrowers))
            .ToList();

        return new PagedResult<AlsoBorrowedBookReadModel>(items, totalCount);
    }
}
