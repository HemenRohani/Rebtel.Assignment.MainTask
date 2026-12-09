using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.Infrastructure;

namespace Rebtel.Assignment.MainTask.SystemTests.Fixtures;

public sealed class LibrarySystemFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"RebtelLibraryDb_Sys_{Guid.NewGuid():N}";
    private WebApplicationFactory<Service.Program> _serviceFactory = null!;
    private WebApplicationFactory<WebApi.Program> _webApiFactory = null!;

    public HttpClient ApiClient { get; private set; } = null!;

    private string ConnectionString =>
        $"Server=(localdb)\\mssqllocaldb;Database={_databaseName};Trusted_Connection=True;MultipleActiveResultSets=true";

    public Task InitializeAsync()
    {
        _serviceFactory = new WebApplicationFactory<Service.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
                builder.UseSetting("Database:AutoMigrate", "true");
                builder.UseSetting("Database:SeedSampleData", "true");
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.AddDbContextPool<AppDbContext>(options =>
                        options.UseSqlServer(
                            ConnectionString,
                            sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));
                });
            });

        // Ensure Service host and isolated test DB migration/seeding are initialized.
        _ = _serviceFactory.Server;

        var serviceBaseAddress = _serviceFactory.Server.BaseAddress;

        _webApiFactory = new WebApplicationFactory<WebApi.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ServiceGrpc:Address", serviceBaseAddress.ToString());
                builder.ConfigureTestServices(services =>
                {
                    ConfigureGrpcClient<BookGrpc.BookGrpcClient>(services, serviceBaseAddress);
                    ConfigureGrpcClient<UserGrpc.UserGrpcClient>(services, serviceBaseAddress);
                    ConfigureGrpcClient<LoanGrpc.LoanGrpcClient>(services, serviceBaseAddress);
                    ConfigureGrpcClient<AnalyticsGrpc.AnalyticsGrpcClient>(services, serviceBaseAddress);
                });
            });

        ApiClient = _webApiFactory.CreateClient();
        return Task.CompletedTask;
    }

    private void ConfigureGrpcClient<TClient>(IServiceCollection services, Uri baseAddress)
        where TClient : class
    {
        services
            .AddGrpcClient<TClient>(o => o.Address = baseAddress)
            .ConfigurePrimaryHttpMessageHandler(() => new ResponseVersionHandler(_serviceFactory.Server.CreateHandler()));
    }

    public async Task DisposeAsync()
    {
        ApiClient?.Dispose();

        if (_webApiFactory is not null)
        {
            await _webApiFactory.DisposeAsync();
        }

        if (_serviceFactory is not null)
        {
            await using (var scope = _serviceFactory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureDeletedAsync();
            }

            await _serviceFactory.DisposeAsync();
        }
    }

    private sealed class ResponseVersionHandler(HttpMessageHandler innerHandler)
        : DelegatingHandler(innerHandler)
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            response.Version = request.Version;
            return response;
        }
    }
}
