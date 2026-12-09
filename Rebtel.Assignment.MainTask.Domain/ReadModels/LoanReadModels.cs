namespace Rebtel.Assignment.MainTask.Domain.ReadModels;

/// <summary>Flat projection of a loan with the book title and borrower name, for read endpoints.</summary>
public sealed record LoanReadModel(
    Guid Id,
    Guid BookId,
    string BookTitle,
    Guid UserId,
    string UserFullName,
    DateTime BorrowedAtUtc,
    DateTime DueDateUtc,
    DateTime? ReturnedAtUtc);

/// <summary>Minimal projection of a returned loan needed for reading-pace calculations.</summary>
public sealed record ReturnedLoanReadModel(
    Guid LoanId,
    Guid BookId,
    string BookTitle,
    int PageCount,
    DateTime BorrowedAtUtc,
    DateTime ReturnedAtUtc);
