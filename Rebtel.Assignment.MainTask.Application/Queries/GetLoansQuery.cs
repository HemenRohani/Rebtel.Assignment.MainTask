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
        var page = Pagination.Resolve(request.Limit, request.Offset);
        if (page.IsFailure)
            return page.Error;
        var (limit, offset) = page.Value;

        var paged = await loanRepository.GetLoansAsync(
            request.UserId,
            request.BookId,
            request.ActiveOnly,
            limit,
            offset,
            cancellationToken);

        var dtos = paged.Items.Select(LoanDto.From).ToList();

        return new PagedResult<LoanDto>(dtos, paged.TotalCount, limit, offset);
    }
}
