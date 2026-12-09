using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;

namespace Rebtel.Assignment.MainTask.Domain.Repositories;

public interface IUserRepository
{
    Task AddAsync(User entity, CancellationToken cancellationToken = default);
    /// <summary>Loads a tracked entity, for commands that modify it.</summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Loads an untracked entity, for read-only queries.</summary>
    Task<User?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<PagedResult<User>> GetAllOrderedAsync(int limit, int offset, CancellationToken cancellationToken = default);
    Task<PagedResult<TopBorrowerReadModel>> GetTopBorrowersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        int offset,
        CancellationToken cancellationToken = default);
}
