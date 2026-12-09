using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;

namespace Rebtel.Assignment.MainTask.Domain.Repositories;

public interface ILoanRepository
{
    Task AddAsync(Loan entity, CancellationToken cancellationToken = default);

    /// <summary>Loads a tracked loan with its book and user, for commands that modify it.</summary>
    Task<Loan?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Read-only projection of a single loan.</summary>
    Task<LoanReadModel?> GetLoanDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<LoanReadModel>> GetLoansAsync(
        Guid? userId,
        Guid? bookId,
        bool? activeOnly,
        int limit,
        int offset,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveLoanAsync(Guid userId, Guid bookId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReturnedLoanReadModel>> GetReturnedLoansForUserAsync(
        Guid userId,
        Guid? bookId,
        CancellationToken cancellationToken = default);

    void Update(Loan entity);
}
