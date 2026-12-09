using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Commands;

public sealed record BorrowBookCommand(
    Guid BookId,
    Guid UserId,
    int LoanDurationDays = 14) : IRequest<Result<LoanDto>>;

public sealed class BorrowBookCommandHandler(
    IBookRepository bookRepository,
    IUserRepository userRepository,
    ILoanRepository loanRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<BorrowBookCommand, Result<LoanDto>>
{
    public async Task<Result<LoanDto>> Handle(BorrowBookCommand request, CancellationToken cancellationToken)
    {
        var book = await bookRepository.GetByIdAsync(request.BookId, cancellationToken);
        if (book is null)
            return Errors.NotFound($"Book '{request.BookId}' was not found.");

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
            return Errors.NotFound($"User '{request.UserId}' was not found.");

        var alreadyBorrowed = await loanRepository.HasActiveLoanAsync(user.Id, book.Id, cancellationToken);
        if (alreadyBorrowed)
            return Errors.Conflict($"User '{user.FullName}' already has an active loan for '{book.Title}'.");

        var borrowError = DomainResult.Try(book.BorrowCopy);
        if (borrowError is not null)
            return borrowError;

        var loanResult = DomainResult.Try(() => Loan.Create(book.Id, user.Id, timeProvider.GetUtcNow().UtcDateTime, request.LoanDurationDays));
        if (loanResult.IsFailure)
            return loanResult.Error;
        var loan = loanResult.Value;

        await loanRepository.AddAsync(loan, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoanDto(
            loan.Id,
            book.Id,
            book.Title,
            user.Id,
            user.FullName,
            loan.BorrowedAtUtc,
            loan.DueDateUtc,
            loan.ReturnedAtUtc,
            loan.Status);
    }
}