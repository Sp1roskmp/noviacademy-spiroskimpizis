using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;
using WorldRank.Application;
using WorldRank.Application.Interfaces;
using WorldRank.Infrastructure;
using WorldRank.Infrastructure.Caching;

namespace WorldRank;

public static class DependencyInjection
{
    // Composition root: wires up every layer's services in one place.
    public static IServiceCollection AddWorldRank(this IServiceCollection services, string connectionString)
    {
        // Microsoft.Extensions.Logging with NLog as the provider, so components
        // can receive an ILogger<T> through constructor injection.
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.SetMinimumLevel(LogLevel.Trace); // NLog rules in nlog.config decide the real thresholds
            builder.AddNLog();
        });

        services.AddApplication();
        services.AddInfrastructure(connectionString);

        // Day 6: the services now cache through the ICache port; the console
        // wires the same in-memory adapter the API uses.
        services.AddMemoryCache();
        services.AddSingleton<ICache, MemoryCacheStore>();

        return services;
    }
}
