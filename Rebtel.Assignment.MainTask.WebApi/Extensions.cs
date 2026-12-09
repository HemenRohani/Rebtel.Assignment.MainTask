using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.WebApi.Health;
using Rebtel.Assignment.MainTask.WebApi.Interceptors;

namespace Rebtel.Assignment.MainTask.WebApi;

public static class Extensions
{
    public static IServiceCollection AddWebApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddProblemDetails();

        // Rate limiting: fixed window — 100 requests per 60 seconds per client IP
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("fixed", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromSeconds(60),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));
        });

        var serviceUri = new Uri(
            configuration["ServiceGrpc:Address"]
            ?? "http://localhost:5104");

        // Shared gRPC deadline interceptor — 30-second default for all calls
        services.AddSingleton(new GrpcDeadlineInterceptor(TimeSpan.FromSeconds(30)));

        services
            .AddGrpcClient<BookGrpc.BookGrpcClient>(o =>
            {
                o.Address = serviceUri;
                o.ChannelOptionsActions.Add(opts => opts.MaxReceiveMessageSize = 2 * 1024 * 1024); // 2 MB
            })
            .AddInterceptor<GrpcDeadlineInterceptor>();
        services
            .AddGrpcClient<UserGrpc.UserGrpcClient>(o =>
            {
                o.Address = serviceUri;
                o.ChannelOptionsActions.Add(opts => opts.MaxReceiveMessageSize = 2 * 1024 * 1024); // 2 MB
            })
            .AddInterceptor<GrpcDeadlineInterceptor>();
        services
            .AddGrpcClient<LoanGrpc.LoanGrpcClient>(o =>
            {
                o.Address = serviceUri;
                o.ChannelOptionsActions.Add(opts => opts.MaxReceiveMessageSize = 2 * 1024 * 1024); // 2 MB
            })
            .AddInterceptor<GrpcDeadlineInterceptor>();
        services
            .AddGrpcClient<AnalyticsGrpc.AnalyticsGrpcClient>(o =>
            {
                o.Address = serviceUri;
                o.ChannelOptionsActions.Add(opts => opts.MaxReceiveMessageSize = 2 * 1024 * 1024); // 2 MB
            })
            .AddInterceptor<GrpcDeadlineInterceptor>();

        // Health checks
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddUrlGroup(
                new Uri(serviceUri, "/health"),
                name: "grpc-service",
                tags: ["ready"]);

        return services;
    }

    public static IServiceCollection AddWebApiOpenTelemetry(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .WithMetrics(builder => builder
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddPrometheusExporter());

        return services;
    }
}