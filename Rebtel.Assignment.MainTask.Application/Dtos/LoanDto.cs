using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Enums;
using Rebtel.Assignment.MainTask.Domain.ReadModels;

namespace Rebtel.Assignment.MainTask.Application.Dtos;

public sealed record LoanDto(
    Guid Id,
    Guid BookId,
    string BookTitle,
    Guid UserId,
    string UserFullName,
    DateTime BorrowedAtUtc,
    DateTime DueDateUtc,
    DateTime? ReturnedAtUtc,
    LoanStatus Status)
{
    public static LoanDto From(LoanReadModel loan) => new(
        loan.Id,
        loan.BookId,
        loan.BookTitle,
        loan.UserId,
        loan.UserFullName,
        loan.BorrowedAtUtc,
        loan.DueDateUtc,
        loan.ReturnedAtUtc,
        loan.ReturnedAtUtc.HasValue ? LoanStatus.Returned : LoanStatus.Active);

    public static LoanDto From(Loan loan, string bookTitle, string userFullName) => new(
        loan.Id,
        loan.BookId,
        bookTitle,
        loan.UserId,
        userFullName,
        loan.BorrowedAtUtc,
        loan.DueDateUtc,
        loan.ReturnedAtUtc,
        loan.Status);
}
