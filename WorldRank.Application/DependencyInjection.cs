using MediatR;
using Microsoft.Extensions.DependencyInjection;
using WorldRank.Application.Behaviors;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;

namespace WorldRank.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR scans this assembly and auto-registers every IRequestHandler<,>.
        // The open behavior wraps all of them with logging (cross-cutting concern in one place).
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
        });

        // All strategies are registered under the same interface. The caller resolves
        // them as a collection and picks the one whose Operation matches - no factory.
        services.AddSingleton<IFundsStrategy, AddFundsStrategy>();
        services.AddSingleton<IFundsStrategy, SubtractFundsStrategy>();
        services.AddSingleton<IFundsStrategy, ForceSubtractFundsStrategy>();

        // Kept because the console app AND the MediatR handlers delegate to these services.
        // Scoped (not Singleton): they depend on repositories backed by a scoped DbContext.
        services.AddScoped<PlayerService>();
        services.AddScoped<WalletService>();

        return services;
    }
}
