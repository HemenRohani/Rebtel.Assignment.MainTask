using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetLoansQuery(
    Guid? UserId = null,
    Guid? BookId = null,
    bool? ActiveOnly = null,
    int Limit = 20,
    int Offset = 0) : IRequest<Result<PagedResult<LoanDto>>>;

public sealed class GetLoansQueryHandler(ILoanRepository loanRepository)
    : IRequestHandler<GetLoansQuery, Result<PagedResult<LoanDto>>>
{
    public async Task<Result<PagedResult<LoanDto>>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
    {
        if (request.Limit is < 1 or > 100)
            return Errors.Validation("Limit must be between 1 and 100.");
        if (request.Offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        var paged = await loanRepository.GetLoansAsync(
            request.UserId,
            request.BookId,
            request.ActiveOnly,
            request.Limit,
            request.Offset,
            cancellationToken);

        var dtos = paged.Items
            .Select(l => new LoanDto(
                l.Id,
                l.BookId,
                l.Book.Title,
                l.UserId,
                l.User.FullName,
                l.BorrowedAtUtc,
                l.DueDateUtc,
                l.ReturnedAtUtc,
                l.Status))
            .ToList();

        return new PagedResult<LoanDto>(dtos, paged.TotalCount);
    }
}