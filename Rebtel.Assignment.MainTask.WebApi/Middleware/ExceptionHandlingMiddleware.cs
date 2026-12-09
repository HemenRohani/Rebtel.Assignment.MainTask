using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace Rebtel.Assignment.MainTask.WebApi.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RpcException ex)
        {
            await WriteRpcProblemDetailsAsync(context, ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception while processing HTTP request {Method} {Path}",
                context.Request.Method, context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = "An unexpected error occurred.",
                Instance = context.Request.Path
            };

            await context.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }
    }

    private async Task WriteRpcProblemDetailsAsync(HttpContext context, RpcException ex)
    {
        var (statusCode, title) = MapStatusCode(ex.StatusCode);

        logger.LogWarning(ex, "gRPC call failed with status {GrpcStatus} -> HTTP {HttpStatus}",
            ex.StatusCode, statusCode);

        context.Response.StatusCode = statusCode;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            // 4xx details are business messages written for the caller. 5xx details can carry
            // transport/internal exception text, so they are logged above but not returned.
            Detail = statusCode < StatusCodes.Status500InternalServerError
                ? ex.Status.Detail
                : "The request could not be completed. Please try again later.",
            Instance = context.Request.Path
        };

        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }

    public static (int StatusCode, string Title) MapStatusCode(StatusCode grpcStatusCode) =>
        grpcStatusCode switch
        {
            StatusCode.NotFound => (StatusCodes.Status404NotFound, "Resource Not Found"),
            StatusCode.InvalidArgument or StatusCode.OutOfRange => (StatusCodes.Status400BadRequest, "Validation Error"),
            StatusCode.AlreadyExists or StatusCode.FailedPrecondition or StatusCode.Aborted => (StatusCodes.Status409Conflict, "Business Rule Conflict"),
            StatusCode.DeadlineExceeded => (StatusCodes.Status504GatewayTimeout, "Service Timeout"),
            StatusCode.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable"),
            StatusCode.Cancelled => (499, "Client Closed Request"),
            _ => (StatusCodes.Status500InternalServerError, "Service Error")
        };
}
