using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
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

        // Health checks. The Service exposes /health on its separate HTTP/1.1 management endpoint,
        // because its gRPC endpoint is HTTP/2-only.
        var serviceHealthUri = new Uri(
            configuration["ServiceGrpc:HealthAddress"]
            ?? "http://localhost:5105");

        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddUrlGroup(
                new Uri(serviceHealthUri, "/health/ready"),
                name: "grpc-service",
                tags: ["ready"]);

        // Behind a reverse proxy / load balancer, use X-Forwarded-For as the client IP so the
        // per-IP rate limiter partitions real clients instead of one shared proxy address.
        // Only proxies listed in ForwardedHeaders:KnownProxies (plus loopback) are trusted.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            {
                if (IPAddress.TryParse(proxy, out var address))
                {
                    options.KnownProxies.Add(address);
                }
            }
        });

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