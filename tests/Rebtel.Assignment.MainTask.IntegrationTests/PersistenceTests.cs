using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;
using Rebtel.Assignment.MainTask.Infrastructure;
using Rebtel.Assignment.MainTask.Infrastructure.Seeding;
using Rebtel.Assignment.MainTask.IntegrationTests.Fixtures;

namespace Rebtel.Assignment.MainTask.IntegrationTests;

public sealed class PersistenceTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Seeder_ShouldPopulateDatabaseIdempotently()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await LibraryDataSeeder.SeedAsync(db);
        await LibraryDataSeeder.SeedAsync(db); // second run must be a no-op

        var booksCount = await db.Books.CountAsync();
        var usersCount = await db.Users.CountAsync();
        var loansCount = await db.Loans.CountAsync();

        booksCount.Should().Be(6);
        usersCount.Should().Be(5);
        loansCount.Should().Be(15);
    }

    [Fact]
    public async Task UniqueConstraints_ShouldThrowConflictException_ForDuplicateIsbnOrEmail()
    {
        await fixture.ResetDatabaseAsync();

        await using (var setupScope = fixture.CreateScope())
        {
            var bookRepo = setupScope.ServiceProvider.GetRequiredService<IBookRepository>();
            var userRepo = setupScope.ServiceProvider.GetRequiredService<IUserRepository>();
            var uow = setupScope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await bookRepo.AddAsync(new Book("Book 1", "Author", new Isbn("9789999999991"), 200, 1, 2020));
            await userRepo.AddAsync(new User("User 1", new Email("unique@library.local")));
            await uow.SaveChangesAsync();
        }

        await using (var conflictScope = fixture.CreateScope())
        {
            var bookRepo = conflictScope.ServiceProvider.GetRequiredService<IBookRepository>();
            var uow = conflictScope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await bookRepo.AddAsync(new Book("Book 2", "Author", new Isbn("9789999999991"), 250, 2, 2021));
            var act = () => uow.SaveChangesAsync();

            await act.Should().ThrowAsync<ConflictException>();
        }

        await using (var userConflictScope = fixture.CreateScope())
        {
            var userRepo = userConflictScope.ServiceProvider.GetRequiredService<IUserRepository>();
            var uow = userConflictScope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await userRepo.AddAsync(new User("User 2", new Email("UNIQUE@library.local")));
            var act = () => uow.SaveChangesAsync();

            await act.Should().ThrowAsync<ConflictException>();
        }
    }

    [Fact]
    public async Task OptimisticConcurrency_ShouldThrowConflictException_WhenLastCopyIsBorrowedConcurrently()
    {
        await fixture.ResetDatabaseAsync();

        Guid bookId;
        await using (var setupScope = fixture.CreateScope())
        {
            var bookRepo = setupScope.ServiceProvider.GetRequiredService<IBookRepository>();
            var uow = setupScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var book = new Book("Concurrency Book", "Author", new Isbn("9788888888880"), 300, 1, 2023);
            bookId = book.Id;
            await bookRepo.AddAsync(book);
            await uow.SaveChangesAsync();
        }

        await using var scopeA = fixture.CreateScope();
        await using var scopeB = fixture.CreateScope();

        var bookA = await scopeA.ServiceProvider.GetRequiredService<IBookRepository>().GetByIdAsync(bookId);
        var bookB = await scopeB.ServiceProvider.GetRequiredService<IBookRepository>().GetByIdAsync(bookId);

        bookA!.BorrowCopy();
        bookB!.BorrowCopy();

        scopeA.ServiceProvider.GetRequiredService<IBookRepository>().Update(bookA);
        await scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        scopeB.ServiceProvider.GetRequiredService<IBookRepository>().Update(bookB);
        var act = () => scopeB.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        await act.Should().ThrowAsync<ConflictException>();
    }
}
