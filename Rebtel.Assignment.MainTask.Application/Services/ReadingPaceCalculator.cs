using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;

namespace Rebtel.Assignment.MainTask.Application.Services;

public interface IReadingPaceCalculator
{
    UserReadingPaceDto Calculate(User user, IReadOnlyList<ReturnedLoanReadModel> returnedLoans);
}

/// <summary>
/// Estimates reading pace from completed loans, assuming a returned book was read in full.
/// Each loan's duration is clamped to at least <see cref="MinimumDurationDays"/> so that
/// same-day returns neither divide by zero nor produce extreme pages-per-day values.
/// </summary>
public sealed class ReadingPaceCalculator : IReadingPaceCalculator
{
    public const double MinimumDurationDays = 1.0;

    public UserReadingPaceDto Calculate(User user, IReadOnlyList<ReturnedLoanReadModel> returnedLoans)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(returnedLoans);

        var completedItems = new List<BookReadingPaceItemDto>(returnedLoans.Count);
        double totalDurationDays = 0;
        int totalPagesRead = 0;

        foreach (var loan in returnedLoans)
        {
            var rawDays = (loan.ReturnedAtUtc - loan.BorrowedAtUtc).TotalDays;
            var effectiveDays = Math.Max(MinimumDurationDays, rawDays);

            totalDurationDays += effectiveDays;
            totalPagesRead += loan.PageCount;

            completedItems.Add(new BookReadingPaceItemDto(
                loan.LoanId,
                loan.BookId,
                loan.BookTitle,
                loan.PageCount,
                loan.BorrowedAtUtc,
                loan.ReturnedAtUtc,
                Round(effectiveDays),
                Round(loan.PageCount / effectiveDays)));
        }

        var averagePagesPerDay = totalDurationDays > 0
            ? Round(totalPagesRead / totalDurationDays)
            : 0.0;

        return new UserReadingPaceDto(
            user.Id,
            user.FullName,
            completedItems.Count,
            totalPagesRead,
            Round(totalDurationDays),
            averagePagesPerDay,
            completedItems);
    }

    private static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
