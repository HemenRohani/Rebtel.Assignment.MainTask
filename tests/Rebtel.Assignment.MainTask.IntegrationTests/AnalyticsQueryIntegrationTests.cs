using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;
using Rebtel.Assignment.MainTask.IntegrationTests.Fixtures;

namespace Rebtel.Assignment.MainTask.IntegrationTests;

public sealed class AnalyticsQueryIntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task AnalyticsQueries_ShouldReturnAccurateAggregationsFromSqlServer()
    {
        await fixture.ResetDatabaseAsync();

        var anchor = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        var targetBook = new Book("Target Book", "Author A", new Isbn("9780000000019"), 400, 5, 2020);
        var coBook1 = new Book("Co Book 1", "Author B", new Isbn("9780000000026"), 300, 5, 2021);
        var coBook2 = new Book("Co Book 2", "Author C", new Isbn("9780000000033"), 250, 5, 2022);
        var unrelatedBook = new Book("Unrelated Book", "Author D", new Isbn("9780000000040"), 180, 5, 2023);

        var alice = new User("Alice", new Email("alice.int@library.local"));
        var bob = new User("Bob", new Email("bob.int@library.local"));
        var charlie = new User("Charlie", new Email("charlie.int@library.local"));

        await using (var setupScope = fixture.CreateScope())
        {
            var bookRepo = setupScope.ServiceProvider.GetRequiredService<IBookRepository>();
            var userRepo = setupScope.ServiceProvider.GetRequiredService<IUserRepository>();
            var loanRepo = setupScope.ServiceProvider.GetRequiredService<ILoanRepository>();
            var uow = setupScope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            foreach (var b in new[] { targetBook, coBook1, coBook2, unrelatedBook })
                await bookRepo.AddAsync(b);

            foreach (var u in new[] { alice, bob, charlie })
                await userRepo.AddAsync(u);

            // Alice: borrowed Target (in window), CoBook1 (in window), CoBook2 (outside window - older)
            await loanRepo.AddAsync(new Loan(targetBook.Id, alice.Id, anchor.AddDays(-10), anchor.AddDays(4), anchor.AddDays(-2)));
            await loanRepo.AddAsync(new Loan(coBook1.Id, alice.Id, anchor.AddDays(-5), anchor.AddDays(9), null));
            await loanRepo.AddAsync(new Loan(coBook2.Id, alice.Id, anchor.AddDays(-40), anchor.AddDays(-26), anchor.AddDays(-30)));

            // Bob: borrowed Target (in window), CoBook1 (in window), Target again earlier (outside window)
            await loanRepo.AddAsync(new Loan(targetBook.Id, bob.Id, anchor.AddDays(-8), anchor.AddDays(6), anchor.AddDays(-1)));
            await loanRepo.AddAsync(new Loan(coBook1.Id, bob.Id, anchor.AddDays(-3), anchor.AddDays(11), null));
            await loanRepo.AddAsync(new Loan(targetBook.Id, bob.Id, anchor.AddDays(-50), anchor.AddDays(-36), anchor.AddDays(-42)));

            // Charlie: did NOT borrow Target, only UnrelatedBook (in window)
            await loanRepo.AddAsync(new Loan(unrelatedBook.Id, charlie.Id, anchor.AddDays(-4), anchor.AddDays(10), null));

            await uow.SaveChangesAsync();
        }

        await using var queryScope = fixture.CreateScope();
        var books = queryScope.ServiceProvider.GetRequiredService<IBookRepository>();
        var users = queryScope.ServiceProvider.GetRequiredService<IUserRepository>();
        var loans = queryScope.ServiceProvider.GetRequiredService<ILoanRepository>();

        // 1. Most borrowed books overall: Target (3), CoBook1 (2), CoBook2 (1), Unrelated (1)
        var mostBorrowed = await books.GetMostBorrowedBooksAsync(10, 0, null, null);
        mostBorrowed.Items.Should().HaveCount(4);
        mostBorrowed.Items[0].BookId.Should().Be(targetBook.Id);
        mostBorrowed.Items[0].TotalBorrows.Should().Be(3);
        mostBorrowed.Items[1].BookId.Should().Be(coBook1.Id);
        mostBorrowed.Items[1].TotalBorrows.Should().Be(2);
        mostBorrowed.Items[1].ActiveBorrows.Should().Be(2);

        // 2. Top borrowers in last 15 days [anchor-15 .. anchor]
        var topBorrowers = await users.GetTopBorrowersAsync(anchor.AddDays(-15), anchor, 10, 0);
        topBorrowers.Items.Should().HaveCount(3);
        topBorrowers.Items.Where(x => x.BorrowCount == 2).Select(x => x.UserId)
            .Should().BeEquivalentTo([alice.Id, bob.Id]);
        topBorrowers.Items.Last().UserId.Should().Be(charlie.Id);
        topBorrowers.Items.Last().BorrowCount.Should().Be(1);

        // 3. Returned loans for Alice (2 returned, 1 active excluded)
        var aliceReturned = await loans.GetReturnedLoansForUserAsync(alice.Id, null);
        aliceReturned.Should().HaveCount(2);
        aliceReturned.All(l => l.ReturnedAtUtc >= l.BorrowedAtUtc).Should().BeTrue();

        // 4. Also borrowed for TargetBook: CoBook1 (2 co-borrowers), CoBook2 (1 co-borrower), Unrelated excluded
        var alsoBorrowed = await books.GetAlsoBorrowedBooksAsync(targetBook.Id, 10, 0);
        alsoBorrowed.Items.Should().HaveCount(2);
        alsoBorrowed.Items[0].BookId.Should().Be(coBook1.Id);
        alsoBorrowed.Items[0].CoBorrowerCount.Should().Be(2);
        alsoBorrowed.Items[1].BookId.Should().Be(coBook2.Id);
        alsoBorrowed.Items[1].CoBorrowerCount.Should().Be(1);
    }
}
