using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetLoanByIdQuery(Guid LoanId) : IRequest<Result<LoanDto>>;

public sealed class GetLoanByIdQueryHandler(ILoanRepository loanRepository)
    : IRequestHandler<GetLoanByIdQuery, Result<LoanDto>>
{
    public async Task<Result<LoanDto>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
    {
        var loan = await loanRepository.GetByIdWithDetailsAsync(request.LoanId, cancellationToken);
        if (loan is null)
            return Errors.NotFound($"Loan '{request.LoanId}' was not found.");

        return new LoanDto(
            loan.Id,
            loan.BookId,
            loan.Book.Title,
            loan.UserId,
            loan.User.FullName,
            loan.BorrowedAtUtc,
            loan.DueDateUtc,
            loan.ReturnedAtUtc,
            loan.Status);
    }
}