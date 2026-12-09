using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Application;
using Rebtel.Assignment.MainTask.Infrastructure;
using Rebtel.Assignment.MainTask.Infrastructure.Seeding;
using Rebtel.Assignment.MainTask.Service.Health;
using Rebtel.Assignment.MainTask.Service.Services;
using Serilog;

namespace Rebtel.Assignment.MainTask.Service;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog((context, services, configuration) =>
            configuration.ReadFrom.Configuration(context.Configuration));

        builder.Services
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddServiceLayer()
            .AddServiceHealthChecks(builder.Configuration)
            .AddServiceOpenTelemetry();

        var app = builder.Build();

        app.UseSerilogRequestLogging();

        await InitializeDatabaseAsync(app);

        // OpenTelemetry Prometheus scraping endpoint
        app.UseOpenTelemetryPrometheusScrapingEndpoint();

        // Health checks and metrics are served on the HTTP/1.1 "Management" endpoint (see Kestrel:Endpoints);
        // the "Grpc" endpoint is HTTP/2-only because cleartext HTTP/2 cannot be negotiated alongside HTTP/1.1.
        // Liveness (K8s livenessProbe) and readiness (K8s readinessProbe):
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

        app.MapGrpcService<BookGrpcService>();
        app.MapGrpcService<UserGrpcService>();
        app.MapGrpcService<LoanGrpcService>();
        app.MapGrpcService<AnalyticsGrpcService>();

        app.MapGet("/", () => "Library gRPC Service is running. Communicate via gRPC endpoints.");

        await app.RunAsync();
    }

    private static async Task InitializeDatabaseAsync(WebApplication app)
    {
        var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", true);
        var seedSampleData = app.Configuration.GetValue("Database:SeedSampleData", true);

        if (!autoMigrate && !seedSampleData)
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (autoMigrate)
        {
            await dbContext.Database.MigrateAsync();
        }

        if (seedSampleData)
        {
            await LibraryDataSeeder.SeedAsync(dbContext);
        }
    }
}