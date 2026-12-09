using Rebtel.Assignment.MainTask.Domain.Enums;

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
    LoanStatus Status);
