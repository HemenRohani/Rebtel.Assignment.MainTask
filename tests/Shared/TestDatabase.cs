using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Rebtel.Assignment.MainTask.Tests.Shared;

/// <summary>
/// Resolves the SQL Server used by database-backed tests, in this order:
/// <list type="number">
///   <item><c>TEST_SQLSERVER_CONNECTION</c> environment variable (any SQL Server, e.g. a CI service container);</item>
///   <item>LocalDB (<c>(localdb)\mssqllocaldb</c>) on Windows;</item>
///   <item>otherwise a throwaway SQL Server container started via Testcontainers (requires Docker).</item>
/// </list>
/// Every caller gets its own database name on the shared server, so test classes stay isolated.
/// </summary>
public static class TestDatabase
{
    public const string ConnectionEnvironmentVariable = "TEST_SQLSERVER_CONNECTION";

    private static readonly SemaphoreSlim ContainerGate = new(1, 1);
    private static MsSqlContainer? _container;

    public static async Task<string> GetConnectionStringAsync(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(await GetServerConnectionStringAsync())
        {
            InitialCatalog = databaseName,
            MultipleActiveResultSets = true,
            TrustServerCertificate = true
        };

        return builder.ConnectionString;
    }

    private static async Task<string> GetServerConnectionStringAsync()
    {
        var configured = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        if (OperatingSystem.IsWindows())
        {
            return @"Server=(localdb)\mssqllocaldb;Integrated Security=True";
        }

        await ContainerGate.WaitAsync();
        try
        {
            if (_container is null)
            {
                // Shared by all test classes in this process; Testcontainers' resource reaper
                // removes it when the test run ends.
                var container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
                await container.StartAsync();
                _container = container;
            }

            return _container.GetConnectionString();
        }
        finally
        {
            ContainerGate.Release();
        }
    }
}
