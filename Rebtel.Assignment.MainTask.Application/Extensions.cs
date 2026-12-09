using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Rebtel.Assignment.MainTask.Application.Services;

namespace Rebtel.Assignment.MainTask.Application;

public static class Extensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
        });

        services.AddSingleton<IReadingPaceCalculator, ReadingPaceCalculator>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
