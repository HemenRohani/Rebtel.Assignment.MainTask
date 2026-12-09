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
    /// <summary>
    /// How many times to attempt the borrow when another request updates the same book
    /// concurrently (rowversion conflict). Each retry re-reads the book, so a request only
    /// fails with a conflict if copies have actually run out or contention persists.
    /// </summary>
    public const int MaxAttempts = 3;

    public async Task<Result<LoanDto>> Handle(BorrowBookCommand request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await BorrowOnceAsync(request, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                unitOfWork.DiscardChanges();
            }
            catch (ConflictException ex)
            {
                // Lost a race on the unique active-loan index, or still contended after all retries.
                unitOfWork.DiscardChanges();
                return Errors.Conflict(ex.Message);
            }
        }
    }

    private async Task<Result<LoanDto>> BorrowOnceAsync(BorrowBookCommand request, CancellationToken cancellationToken)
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

        var loanResult = DomainResult.Try(() => Loan.Create(
            book.Id,
            user.Id,
            timeProvider.GetUtcNow().UtcDateTime,
            request.LoanDurationDays));
        if (loanResult.IsFailure)
            return loanResult.Error;
        var loan = loanResult.Value;

        await loanRepository.AddAsync(loan, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return LoanDto.From(loan, book.Title, user.FullName);
    }
}
