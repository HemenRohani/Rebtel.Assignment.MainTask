using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Enums;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Domain.Entities;

public class Loan : BaseEntity
{
    public Guid BookId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime BorrowedAtUtc { get; private set; }
    public DateTime DueDateUtc { get; private set; }
    public DateTime? ReturnedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Book Book { get; private set; } = null!;
    public User User { get; private set; } = null!;

    public LoanStatus Status => ReturnedAtUtc.HasValue ? LoanStatus.Returned : LoanStatus.Active;
    public bool IsActive => !ReturnedAtUtc.HasValue;

    private Loan() { }

    public Loan(
        Guid bookId,
        Guid userId,
        DateTime borrowedAtUtc,
        DateTime dueDateUtc,
        DateTime? returnedAtUtc = null,
        Guid? id = null,
        DateTime? createdAtUtc = null)
        : base(id ?? Guid.NewGuid(), createdAtUtc ?? borrowedAtUtc)
    {
        if (bookId == Guid.Empty)
            throw new DomainValidationException("BookId is required.");
        if (userId == Guid.Empty)
            throw new DomainValidationException("UserId is required.");

        var normalizedBorrowedAt = EnsureUtc(borrowedAtUtc);
        var normalizedDueDate = EnsureUtc(dueDateUtc);

        if (normalizedDueDate < normalizedBorrowedAt)
            throw new DomainValidationException("Due date cannot be earlier than borrow date.");

        DateTime? normalizedReturnedAt = returnedAtUtc.HasValue ? EnsureUtc(returnedAtUtc.Value) : null;
        if (normalizedReturnedAt.HasValue && normalizedReturnedAt.Value < normalizedBorrowedAt)
            throw new DomainValidationException("Return date cannot be earlier than borrow date.");

        BookId = bookId;
        UserId = userId;
        BorrowedAtUtc = normalizedBorrowedAt;
        DueDateUtc = normalizedDueDate;
        ReturnedAtUtc = normalizedReturnedAt;
    }

    public static Loan Create(Guid bookId, Guid userId, DateTime borrowedAtUtc, int loanDurationDays = 14)
    {
        if (loanDurationDays <= 0)
            throw new DomainValidationException("Loan duration days must be greater than zero.");

        var normalizedBorrowedAt = EnsureUtc(borrowedAtUtc);
        return new Loan(bookId, userId, normalizedBorrowedAt, normalizedBorrowedAt.AddDays(loanDurationDays));
    }

    public void MarkReturned(DateTime returnedAtUtc)
    {
        if (ReturnedAtUtc.HasValue)
        {
            throw new ConflictException($"Loan '{Id}' has already been returned.");
        }

        var normalizedReturnedAt = EnsureUtc(returnedAtUtc);
        if (normalizedReturnedAt < BorrowedAtUtc)
        {
            throw new DomainValidationException("Return date cannot be earlier than borrow date.");
        }

        ReturnedAtUtc = normalizedReturnedAt;
    }
}
