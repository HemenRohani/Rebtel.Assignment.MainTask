using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.WebApi.Models;

namespace Rebtel.Assignment.MainTask.FunctionalTests;

public sealed class WebApiFunctionalTests : IClassFixture<WebApplicationFactory<WebApi.Program>>
{
    private readonly WebApplicationFactory<WebApi.Program> _baseFactory;

    public WebApiFunctionalTests(WebApplicationFactory<WebApi.Program> baseFactory)
    {
        _baseFactory = baseFactory;
    }

    [Fact]
    public async Task HealthLiveEndpoint_ShouldReturnHealthy()
    {
        using var client = _baseFactory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthReadyEndpoint_ShouldReturnUnhealthy_WhenGrpcServiceUnreachable()
    {
        using var client = _baseFactory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task CreateBook_ShouldReturn400_WhenPayloadIsInvalid()
    {
        var bookGrpcClient = Substitute.For<BookGrpc.BookGrpcClient>();
        using var factory = CreateWebApiFactory(services =>
        {
            services.RemoveAll<BookGrpc.BookGrpcClient>();
            services.AddSingleton(bookGrpcClient);
        });
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/books", new
        {
            Title = "",
            Author = "Author",
            Isbn = "123",
            PageCount = 0,
            TotalCopies = 0,
            PublishedYear = 2024
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetBookById_ShouldReturn404ProblemDetails_WhenGrpcReturnsNotFound()
    {
        var bookGrpcClient = Substitute.For<BookGrpc.BookGrpcClient>();
        bookGrpcClient
            .GetBookByIdAsync(Arg.Any<GetBookByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
            .Returns(CreateFailedAsyncUnaryCall<BookReply>(new Status(StatusCode.NotFound, "Book was not found.")));

        using var factory = CreateWebApiFactory(services =>
        {
            services.RemoveAll<BookGrpc.BookGrpcClient>();
            services.AddSingleton(bookGrpcClient);
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/books/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(404);
        problem.Detail.Should().Be("Book was not found.");
    }

    [Fact]
    public async Task GetTopBorrowers_ShouldReturn400_WhenTimeFrameIsMissing()
    {
        var analyticsGrpcClient = Substitute.For<AnalyticsGrpc.AnalyticsGrpcClient>();
        using var factory = CreateWebApiFactory(services =>
        {
            services.RemoveAll<AnalyticsGrpc.AnalyticsGrpcClient>();
            services.AddSingleton(analyticsGrpcClient);
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/analytics/users/top-borrowers");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetMostBorrowedBooks_ShouldMapGrpcReplyToHttpResponse()
    {
        var bookId = Guid.NewGuid();
        var analyticsGrpcClient = Substitute.For<AnalyticsGrpc.AnalyticsGrpcClient>();
        var grpcReply = new GetMostBorrowedBooksReply { TotalCount = 1 };
        grpcReply.Items.Add(new MostBorrowedBookReply
        {
            BookId = bookId.ToString(),
            Title = "Clean Code",
            Author = "Robert C. Martin",
            Isbn = "978-0132350884",
            PageCount = 464,
            TotalCopies = 4,
            AvailableCopies = 3,
            TotalBorrows = 12,
            ActiveBorrows = 1
        });

        analyticsGrpcClient
            .GetMostBorrowedBooksAsync(Arg.Any<GetMostBorrowedBooksRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
            .Returns(CreateAsyncUnaryCall(grpcReply));

        using var factory = CreateWebApiFactory(services =>
        {
            services.RemoveAll<AnalyticsGrpc.AnalyticsGrpcClient>();
            services.AddSingleton(analyticsGrpcClient);
        });
        using var client = factory.CreateClient();

        var paged = await client.GetFromJsonAsync<PagedResponseDto<MostBorrowedBookResponseDto>>("/api/analytics/books/most-borrowed?limit=5");

        paged.Should().NotBeNull();
        paged!.Items.Should().ContainSingle();
        paged.Items[0].BookId.Should().Be(bookId);
        paged.Items[0].TotalBorrows.Should().Be(12);
    }

    private WebApplicationFactory<WebApi.Program> CreateWebApiFactory(Action<IServiceCollection> configureServices) =>
        _baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(configureServices));

    private static AsyncUnaryCall<T> CreateAsyncUnaryCall<T>(T response) =>
        new(
            Task.FromResult(response),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });

    private static AsyncUnaryCall<T> CreateFailedAsyncUnaryCall<T>(Status status) =>
        new(
            Task.FromException<T>(new RpcException(status)),
            Task.FromResult(new Metadata()),
            () => status,
            () => new Metadata(),
            () => { });
}
