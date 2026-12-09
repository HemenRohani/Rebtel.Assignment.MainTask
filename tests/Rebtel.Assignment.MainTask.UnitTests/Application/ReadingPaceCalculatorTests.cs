using FluentAssertions;
using Rebtel.Assignment.MainTask.Application.Services;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.UnitTests.Application;

public sealed class ReadingPaceCalculatorTests
{
    private readonly ReadingPaceCalculator _calculator = new();

    [Fact]
    public void Calculate_ShouldComputeAccuratePagesPerDay_ForCompletedLoans()
    {
        var user = new User("Alice", new Email("alice@test.local"));

        var start1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var loan1 = ReturnedLoan("Book One", 400, start1, start1.AddDays(10));

        var start2 = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var loan2 = ReturnedLoan("Book Two", 200, start2, start2.AddDays(5));

        var result = _calculator.Calculate(user, [loan1, loan2]);

        result.CompletedLoansCount.Should().Be(2);
        result.TotalPagesRead.Should().Be(600);
        result.TotalReadingDays.Should().Be(15.0);
        result.AveragePagesPerDay.Should().Be(40.0);
        result.Books.Should().HaveCount(2);
        result.Books[0].PagesPerDay.Should().Be(40.0);
        result.Books[1].PagesPerDay.Should().Be(40.0);
    }

    [Fact]
    public void Calculate_ShouldClampDurationToMinimumOneDay_ForSameDayReturns()
    {
        var user = new User("Johan", new Email("johan@test.local"));

        var borrowed = new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);
        var loan = ReturnedLoan("Short Book", 352, borrowed, borrowed.AddHours(4)); // same day (< 1 day)

        var result = _calculator.Calculate(user, [loan]);

        result.CompletedLoansCount.Should().Be(1);
        result.TotalReadingDays.Should().Be(1.0);
        result.AveragePagesPerDay.Should().Be(352.0);
        result.Books[0].DurationDays.Should().Be(1.0);
        result.Books[0].PagesPerDay.Should().Be(352.0);
    }

    [Fact]
    public void Calculate_ShouldReturnZero_WhenNoCompletedLoansExist()
    {
        var user = new User("Sara", new Email("sara@test.local"));

        var result = _calculator.Calculate(user, []);

        result.CompletedLoansCount.Should().Be(0);
        result.TotalPagesRead.Should().Be(0);
        result.AveragePagesPerDay.Should().Be(0.0);
        result.Books.Should().BeEmpty();
    }

    private static ReturnedLoanReadModel ReturnedLoan(string title, int pages, DateTime borrowedAtUtc, DateTime returnedAtUtc) =>
        new(Guid.NewGuid(), Guid.NewGuid(), title, pages, borrowedAtUtc, returnedAtUtc);
}
