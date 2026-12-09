using System.Text.Json;
using FluentAssertions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Rebtel.Assignment.MainTask.WebApi.Middleware;

namespace Rebtel.Assignment.MainTask.UnitTests.WebApi;

public sealed class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(StatusCode.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(StatusCode.InvalidArgument, StatusCodes.Status400BadRequest)]
    [InlineData(StatusCode.FailedPrecondition, StatusCodes.Status409Conflict)]
    [InlineData(StatusCode.AlreadyExists, StatusCodes.Status409Conflict)]
    [InlineData(StatusCode.Unavailable, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(StatusCode.DeadlineExceeded, StatusCodes.Status504GatewayTimeout)]
    public async Task InvokeAsync_ShouldMapRpcExceptionToProblemDetails(
        StatusCode grpcStatus,
        int expectedHttpStatus)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/books/123";
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new RpcException(new Status(grpcStatus, "test failure")),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(expectedHttpStatus);
        context.Response.ContentType.Should().StartWith("application/problem+json");

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        problem.Should().NotBeNull();
        problem!.Status.Should().Be(expectedHttpStatus);

        if (expectedHttpStatus < StatusCodes.Status500InternalServerError)
        {
            // Business messages (4xx) are meant for the caller and pass through.
            problem.Detail.Should().Be("test failure");
        }
        else
        {
            // 5xx details may contain transport/internal exception text: never returned to clients.
            problem.Detail.Should().NotContain("test failure");
        }
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotLeakInternalDetail_ForUnmappedGrpcErrors()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new RpcException(new Status(
                StatusCode.Internal,
                "Error starting gRPC call. HttpRequestException: HTTP_1_1_REQUIRED")),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.Should().NotContain("HttpRequestException").And.NotContain("HTTP_1_1_REQUIRED");
    }
}
