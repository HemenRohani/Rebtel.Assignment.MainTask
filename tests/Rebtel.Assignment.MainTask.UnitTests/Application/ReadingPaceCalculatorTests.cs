using FluentAssertions;
using Rebtel.Assignment.MainTask.Application.Services;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.UnitTests.Application;

public sealed class ReadingPaceCalculatorTests
{
    private readonly ReadingPaceCalculator _calculator = new();

    [Fact]
    public void Calculate_ShouldComputeAccuratePagesPerDay_ForCompletedLoans()
    {
        var user = new User("Alice", new Email("alice@test.local"));
        var book1 = new Book("Book One", "Author", new Isbn("9780132350884"), 400, 2, 2020);
        var book2 = new Book("Book Two", "Author", new Isbn("9781449373320"), 200, 2, 2021);

        var start1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var loan1 = CreateLoanWithBook(book1, user.Id, start1, start1.AddDays(10));

        var start2 = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var loan2 = CreateLoanWithBook(book2, user.Id, start2, start2.AddDays(5));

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
        var book = new Book("Short Book", "Author", new Isbn("9780321125217"), 352, 2, 2019);

        var borrowed = new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);
        var returned = borrowed.AddHours(4); // same day (< 1 day)
        var loan = CreateLoanWithBook(book, user.Id, borrowed, returned);

        var result = _calculator.Calculate(user, [loan]);

        result.CompletedLoansCount.Should().Be(1);
        result.TotalReadingDays.Should().Be(1.0);
        result.AveragePagesPerDay.Should().Be(352.0);
        result.Books[0].DurationDays.Should().Be(1.0);
        result.Books[0].PagesPerDay.Should().Be(352.0);
    }

    [Fact]
    public void Calculate_ShouldIgnoreActiveLoans_AndReturnZeroWhenNoCompletedLoansExist()
    {
        var user = new User("Sara", new Email("sara@test.local"));
        var book = new Book("Active Book", "Author", new Isbn("9780134757599"), 300, 1, 2022);
        var activeLoan = CreateLoanWithBook(book, user.Id, DateTime.UtcNow.AddDays(-2), returnedAtUtc: null);

        var result = _calculator.Calculate(user, [activeLoan]);

        result.CompletedLoansCount.Should().Be(0);
        result.TotalPagesRead.Should().Be(0);
        result.AveragePagesPerDay.Should().Be(0.0);
        result.Books.Should().BeEmpty();
    }

    private static Loan CreateLoanWithBook(Book book, Guid userId, DateTime borrowedAtUtc, DateTime? returnedAtUtc)
    {
        var loan = new Loan(book.Id, userId, borrowedAtUtc, borrowedAtUtc.AddDays(14), returnedAtUtc);
        typeof(Loan).GetProperty(nameof(Loan.Book))!.SetValue(loan, book);
        return loan;
    }
}
