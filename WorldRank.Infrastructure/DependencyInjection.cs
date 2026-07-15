using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorldRank.Application.Interfaces;
using WorldRank.Infrastructure.Persistence;
using WorldRank.Infrastructure.Persistence.Context;
using WorldRank.Infrastructure.Repositories;

namespace WorldRank.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // DbContext is Scoped by default — one unit of work per scope.
        // NEVER a singleton: the change tracker is not thread-safe.
        services.AddDbContext<WorldRankDbContext>(options => options.UseSqlServer(connectionString));

        // EF Core repositories replace the in-memory ones — Application and Domain unchanged.
        services.AddScoped<IPlayerRepository, EfPlayerRepository>();
        services.AddScoped<IWalletRepository, EfWalletRepository>();
        services.AddScoped<IRateRepository, EfRateRepository>();

        // Dapper MERGE upserts open their own connection per call.
        services.AddSingleton<IBulkWalletUpsert>(new BulkWalletUpsert(connectionString));
        services.AddSingleton<IBulkRateUpsert>(new BulkRateUpsert(connectionString));

        return services;
    }
}
