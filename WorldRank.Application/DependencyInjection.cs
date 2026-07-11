using Microsoft.Extensions.DependencyInjection;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;

namespace WorldRank.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // All strategies are registered under the same interface. The caller resolves
        // them as a collection and picks the one whose Operation matches - no factory.
        services.AddSingleton<IFundsStrategy, AddFundsStrategy>();
        services.AddSingleton<IFundsStrategy, SubtractFundsStrategy>();
        services.AddSingleton<IFundsStrategy, ForceSubtractFundsStrategy>();

        // Application services that drive the menu use-cases.
        // Scoped (not Singleton): they depend on repositories backed by a scoped DbContext.
        services.AddScoped<PlayerService>();
        services.AddScoped<WalletService>();

        return services;
    }
}
