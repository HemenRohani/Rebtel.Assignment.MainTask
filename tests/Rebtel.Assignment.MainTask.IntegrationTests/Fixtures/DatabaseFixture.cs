using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rebtel.Assignment.MainTask.Infrastructure;
using Rebtel.Assignment.MainTask.Tests.Shared;

namespace Rebtel.Assignment.MainTask.IntegrationTests.Fixtures;

/// <summary>
/// Provides an isolated, migrated SQL Server database per test class
/// (LocalDB on Windows, a Testcontainers SQL Server elsewhere — see <see cref="TestDatabase"/>).
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"RebtelLibraryDb_Int_{Guid.NewGuid():N}";
    private ServiceProvider _serviceProvider = null!;

    public async Task InitializeAsync()
    {
        var connectionString = await TestDatabase.GetConnectionStringAsync(_databaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructureServices(configuration);

        _serviceProvider = services.BuildServiceProvider();

        await using var scope = _serviceProvider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    public AsyncServiceScope CreateScope() => _serviceProvider.CreateAsyncScope();

    public async Task ResetDatabaseAsync()
    {
        await using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Loans.ExecuteDeleteAsync();
        await db.Books.ExecuteDeleteAsync();
        await db.Users.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        if (_serviceProvider is not null)
        {
            await using var scope = _serviceProvider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureDeletedAsync();
            await _serviceProvider.DisposeAsync();
        }
    }
}
