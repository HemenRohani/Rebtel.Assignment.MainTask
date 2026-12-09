using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Rebtel.Assignment.MainTask.WebApi.Health;
using Rebtel.Assignment.MainTask.WebApi.Middleware;
using Serilog;

namespace Rebtel.Assignment.MainTask.WebApi;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog((context, services, configuration) =>
            configuration.ReadFrom.Configuration(context.Configuration));

        builder.Services
            .AddWebApiServices(builder.Configuration)
            .AddWebApiOpenTelemetry();

        var app = builder.Build();

        ConfigureMiddleware(app);

        app.Run();
    }

    private static void ConfigureMiddleware(WebApplication app)
    {
        // Must run first so logging and the per-IP rate limiter see the real client address.
        app.UseForwardedHeaders();
        app.UseSerilogRequestLogging();
        app.UseRateLimiter();
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // OpenTelemetry Prometheus scraping endpoint
        app.UseOpenTelemetryPrometheusScrapingEndpoint();

        // Health checks — liveness (K8s livenessProbe) and readiness (K8s readinessProbe)
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("live"),
            ResponseWriter = HealthResponseWriter.WriteAsync
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = HealthResponseWriter.WriteAsync
        });

        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = HealthResponseWriter.WriteAsync
        });

        app.UseAuthorization();
        app.MapControllers();
    }
}