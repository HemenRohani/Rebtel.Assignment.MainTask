using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;

namespace Rebtel.Assignment.MainTask.Domain.Repositories;

public interface ILoanRepository
{
    Task AddAsync(Loan entity, CancellationToken cancellationToken = default);
    Task<Loan?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<Loan>> GetLoansAsync(
        Guid? userId,
        Guid? bookId,
        bool? activeOnly,
        int limit,
        int offset,
        CancellationToken cancellationToken = default);
    Task<bool> HasActiveLoanAsync(Guid userId, Guid bookId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Loan>> GetReturnedLoansForUserAsync(
        Guid userId,
        Guid? bookId,
        CancellationToken cancellationToken = default);
    void Update(Loan entity);
}
