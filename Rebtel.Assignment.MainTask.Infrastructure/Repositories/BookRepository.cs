using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Infrastructure.Repositories;

// Note on value objects: Isbn is value-converted, so queries select the Isbn object itself
// and read .Value only after materialization (member access on a converted property is not
// translatable to SQL once further operators such as OrderBy/Skip follow the projection).
public sealed class BookRepository(AppDbContext context)
    : GenericRepository<Book>(context), IBookRepository
{
    public async Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var isbnVo = new Isbn(isbn);
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Isbn == isbnVo, cancellationToken);
    }

    public async Task<PagedResult<Book>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default)
    {
        var totalCount = await DbSet.CountAsync(cancellationToken);

        // Title is not unique: Id is the tiebreaker so pages never overlap or skip rows.
        var items = await DbSet
            .AsNoTracking()
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return new PagedResult<Book>(items, totalCount, limit, offset);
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

        var bookStats = loansQuery
            .GroupBy(l => l.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                TotalBorrows = g.Count(),
                ActiveBorrows = g.Sum(l => l.ReturnedAtUtc == null ? 1 : 0)
            });

        // BookId is a required FK, so every group has a book: count the groups without the join.
        var totalCount = await bookStats.CountAsync(cancellationToken);

        var rows = await (
                from stats in bookStats
                join b in DbSet.AsNoTracking() on stats.BookId equals b.Id
                orderby stats.TotalBorrows descending, stats.ActiveBorrows descending, b.Title, b.Id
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
                })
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

        return new PagedResult<MostBorrowedBookReadModel>(items, totalCount, limit, offset);
    }

    public async Task<PagedResult<AlsoBorrowedBookReadModel>> GetAlsoBorrowedBooksAsync(
        Guid bookId,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        // Users who borrowed the given book (used inside IN (...), so no DISTINCT is needed).
        var coBorrowerIds = Context.Loans
            .AsNoTracking()
            .Where(l => l.BookId == bookId)
            .Select(l => l.UserId);

        // One pass over their other loans, grouped by book.
        var bookStats = Context.Loans
            .AsNoTracking()
            .Where(l => l.BookId != bookId && coBorrowerIds.Contains(l.UserId))
            .GroupBy(l => l.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                CoBorrowerCount = g.Select(l => l.UserId).Distinct().Count(),
                TotalBorrowsByCoBorrowers = g.Count()
            });

        var totalCount = await bookStats.CountAsync(cancellationToken);

        var rows = await (
                from stats in bookStats
                join b in DbSet.AsNoTracking() on stats.BookId equals b.Id
                orderby stats.CoBorrowerCount descending, stats.TotalBorrowsByCoBorrowers descending, b.Title, b.Id
                select new
                {
                    b.Id,
                    b.Title,
                    b.Author,
                    b.Isbn,
                    stats.CoBorrowerCount,
                    stats.TotalBorrowsByCoBorrowers
                })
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

        return new PagedResult<AlsoBorrowedBookReadModel>(items, totalCount, limit, offset);
    }
}
