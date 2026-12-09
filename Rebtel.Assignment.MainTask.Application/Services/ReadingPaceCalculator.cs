using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Entities;

namespace Rebtel.Assignment.MainTask.Application.Services;

public interface IReadingPaceCalculator
{
    UserReadingPaceDto Calculate(User user, IReadOnlyList<Loan> returnedLoans);
}

public sealed class ReadingPaceCalculator : IReadingPaceCalculator
{
    public const double MinimumDurationDays = 1.0;

    public UserReadingPaceDto Calculate(User user, IReadOnlyList<Loan> returnedLoans)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(returnedLoans);

        var completedItems = new List<BookReadingPaceItemDto>();
        double totalDurationDays = 0;
        int totalPagesRead = 0;

        foreach (var loan in returnedLoans)
        {
            if (!loan.ReturnedAtUtc.HasValue)
            {
                continue;
            }

            var rawDays = (loan.ReturnedAtUtc.Value - loan.BorrowedAtUtc).TotalDays;
            var effectiveDays = Math.Max(MinimumDurationDays, rawDays);
            var roundedDuration = Math.Round(effectiveDays, 2, MidpointRounding.AwayFromZero);
            var pagesPerDay = Math.Round(loan.Book.PageCount / effectiveDays, 2, MidpointRounding.AwayFromZero);

            totalDurationDays += effectiveDays;
            totalPagesRead += loan.Book.PageCount;

            completedItems.Add(new BookReadingPaceItemDto(
                loan.Id,
                loan.BookId,
                loan.Book.Title,
                loan.Book.PageCount,
                loan.BorrowedAtUtc,
                loan.ReturnedAtUtc.Value,
                roundedDuration,
                pagesPerDay));
        }

        var averagePagesPerDay = totalDurationDays > 0
            ? Math.Round(totalPagesRead / totalDurationDays, 2, MidpointRounding.AwayFromZero)
            : 0.0;

        return new UserReadingPaceDto(
            user.Id,
            user.FullName,
            completedItems.Count,
            totalPagesRead,
            Math.Round(totalDurationDays, 2, MidpointRounding.AwayFromZero),
            averagePagesPerDay,
            completedItems);
    }
}
