using FluentAssertions;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Enums;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.UnitTests.Domain;

public sealed class UserAndLoanTests
{
    [Fact]
    public void UserConstructor_ShouldNormalizeEmailToLowercase()
    {
        var user = new User("  Alice Andersson ", new Email("  Alice.Andersson@Library.LOCAL "));

        user.FullName.Should().Be("Alice Andersson");
        user.Email.Value.Should().Be("alice.andersson@library.local");
    }

    [Theory]
    [InlineData("", "user@example.com")]
    [InlineData("Alice", "")]
    [InlineData("Alice", "not-an-email")]
    public void UserConstructor_ShouldThrowDomainValidationException_WhenInvalid(string name, string email)
    {
        var act = () =>
        {
            var emailVo = new Email(email);
            return new User(name, emailVo);
        };

        act.Should().Throw<DomainValidationException>();
    }

    [Fact]
    public void Loan_MarkReturned_ShouldSetReturnedAtAndStatus()
    {
        var borrowedAt = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
        var loan = Loan.Create(Guid.NewGuid(), Guid.NewGuid(), borrowedAt, 14);

        loan.IsActive.Should().BeTrue();
        loan.Status.Should().Be(LoanStatus.Active);

        var returnedAt = borrowedAt.AddDays(5);
        loan.MarkReturned(returnedAt);

        loan.IsActive.Should().BeFalse();
        loan.Status.Should().Be(LoanStatus.Returned);
        loan.ReturnedAtUtc.Should().Be(returnedAt);
    }

    [Fact]
    public void Loan_MarkReturned_ShouldThrowConflictException_WhenAlreadyReturned()
    {
        var borrowedAt = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
        var loan = Loan.Create(Guid.NewGuid(), Guid.NewGuid(), borrowedAt);
        loan.MarkReturned(borrowedAt.AddDays(3));

        var act = () => loan.MarkReturned(borrowedAt.AddDays(4));

        act.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Loan_MarkReturned_ShouldThrowDomainValidationException_WhenReturnDatePrecedesBorrowDate()
    {
        var borrowedAt = new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc);
        var loan = Loan.Create(Guid.NewGuid(), Guid.NewGuid(), borrowedAt);

        var act = () => loan.MarkReturned(borrowedAt.AddHours(-2));

        act.Should().Throw<DomainValidationException>();
    }
}
