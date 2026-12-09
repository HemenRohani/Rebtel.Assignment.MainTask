using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Commands;

public sealed record ReturnBookCommand(Guid LoanId) : IRequest<Result<LoanDto>>;

public sealed class ReturnBookCommandHandler(
    ILoanRepository loanRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ReturnBookCommand, Result<LoanDto>>
{
    public async Task<Result<LoanDto>> Handle(ReturnBookCommand request, CancellationToken cancellationToken)
    {
        var loan = await loanRepository.GetByIdWithDetailsAsync(request.LoanId, cancellationToken);
        if (loan is null)
            return Errors.NotFound($"Loan '{request.LoanId}' was not found.");

        var markError = DomainResult.Try(() => loan.MarkReturned(timeProvider.GetUtcNow().UtcDateTime));
        if (markError is not null)
            return markError;

        var returnError = DomainResult.Try(loan.Book.ReturnCopy);
        if (returnError is not null)
            return returnError;

        // A concurrent return of the same loan fails the Loan rowversion check → 409.
        var saveError = await unitOfWork.TrySaveChangesAsync(cancellationToken);
        if (saveError is not null)
            return saveError;

        return LoanDto.From(loan, loan.Book.Title, loan.User.FullName);
    }
}
