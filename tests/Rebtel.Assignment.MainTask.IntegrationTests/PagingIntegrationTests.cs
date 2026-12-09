using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;
using Rebtel.Assignment.MainTask.IntegrationTests.Fixtures;

namespace Rebtel.Assignment.MainTask.IntegrationTests;

public sealed class PagingIntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task GetAllOrdered_ShouldReturnEveryRowExactlyOnce_WhenSortKeyTies()
    {
        await fixture.ResetDatabaseAsync();

        // Seven users with the SAME FullName: without an Id tiebreaker, OFFSET/FETCH paging
        // may return a row on two pages and skip another.
        var expectedIds = new List<Guid>();
        await using (var setupScope = fixture.CreateScope())
        {
            var userRepo = setupScope.ServiceProvider.GetRequiredService<IUserRepository>();
            for (var i = 0; i < 7; i++)
            {
                var user = new User("Same Name", new Email($"same.name.{i}@library.local"));
                expectedIds.Add(user.Id);
                await userRepo.AddAsync(user);
            }

            await setupScope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        await using var queryScope = fixture.CreateScope();
        var users = queryScope.ServiceProvider.GetRequiredService<IUserRepository>();

        var seenIds = new List<Guid>();
        for (var offset = 0; offset < expectedIds.Count; offset += 2)
        {
            var page = await users.GetAllOrderedAsync(limit: 2, offset: offset);
            page.TotalCount.Should().Be(expectedIds.Count);
            page.Limit.Should().Be(2);
            page.Offset.Should().Be(offset);
            seenIds.AddRange(page.Items.Select(u => u.Id));
        }

        seenIds.Should().OnlyHaveUniqueItems();
        seenIds.Should().BeEquivalentTo(expectedIds);
    }
}
