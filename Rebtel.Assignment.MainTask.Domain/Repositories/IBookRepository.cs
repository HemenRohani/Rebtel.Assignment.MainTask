using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;

namespace Rebtel.Assignment.MainTask.Domain.Repositories;

public interface IBookRepository
{
    Task AddAsync(Book entity, CancellationToken cancellationToken = default);
    Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);
    Task<PagedResult<Book>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default);
    Task<PagedResult<MostBorrowedBookReadModel>> GetMostBorrowedBooksAsync(
        int limit,
        int offset,
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default);
    Task<PagedResult<AlsoBorrowedBookReadModel>> GetAlsoBorrowedBooksAsync(
        Guid bookId,
        int limit,
        int offset,
        CancellationToken cancellationToken = default);
    void Update(Book entity);
}
