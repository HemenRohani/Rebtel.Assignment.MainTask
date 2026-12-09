using FluentAssertions;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.FunctionalTests.Helpers;
using Rebtel.Assignment.MainTask.Infrastructure;

namespace Rebtel.Assignment.MainTask.FunctionalTests;

public sealed class ServiceGrpcFunctionalTests : IAsyncLifetime
{
    private readonly string _databaseName = $"RebtelLibraryDb_Func_{Guid.NewGuid():N}";
    private WebApplicationFactory<Service.Program> _serviceFactory = null!;
    private GrpcChannel _channel = null!;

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

        var handler = new ResponseVersionHandler(_serviceFactory.Server.CreateHandler());
        _channel = GrpcChannel.ForAddress(_serviceFactory.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = handler
        });

        return Task.CompletedTask;
    }

    [Fact]
    public async Task BookGrpc_GetBooks_ShouldReturnSeededBooks()
    {
        var client = new BookGrpc.BookGrpcClient(_channel);

        var reply = await client.GetBooksAsync(new GetBooksRequest { Limit = 20 });

        reply.Books.Should().HaveCount(6);
        reply.Books.Should().Contain(b => b.Title == "Clean Code");
    }

    [Fact]
    public async Task AnalyticsGrpc_GetUserReadingPace_ShouldThrowNotFound_ForUnknownUser()
    {
        var client = new AnalyticsGrpc.AnalyticsGrpcClient(_channel);

        var act = async () => await client.GetUserReadingPaceAsync(new GetUserReadingPaceRequest
        {
            UserId = Guid.NewGuid().ToString()
        });

        var ex = await act.Should().ThrowAsync<RpcException>();
        ex.Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Fact]
    public async Task AnalyticsGrpc_GetUserReadingPace_ShouldComputePace_ForSeededUser()
    {
        var client = new AnalyticsGrpc.AnalyticsGrpcClient(_channel);

        var reply = await client.GetUserReadingPaceAsync(new GetUserReadingPaceRequest
        {
            UserId = "22222222-2222-2222-2222-222222222201"
        });

        reply.FullName.Should().Be("Alice Andersson");
        reply.CompletedLoansCount.Should().Be(3);
        reply.AveragePagesPerDay.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task LoanGrpc_BorrowBook_ShouldThrowInvalidArgument_ForMalformedGuid()
    {
        var client = new LoanGrpc.LoanGrpcClient(_channel);

        var act = async () => await client.BorrowBookAsync(new BorrowBookRequest
        {
            BookId = "not-a-guid",
            UserId = Guid.NewGuid().ToString()
        });

        var ex = await act.Should().ThrowAsync<RpcException>();
        ex.Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    public async Task DisposeAsync()
    {
        _channel?.Dispose();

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
}
