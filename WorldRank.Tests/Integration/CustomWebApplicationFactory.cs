using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Rates;
using WorldRank.Domain.Enums;
using WorldRank.Infrastructure.Persistence.Context;

namespace WorldRank.Tests.Integration;

// Boots the REAL API pipeline (routing, DI, MediatR, controllers, Problem Details) in-process,
// with three test-only swaps:
//   1. SQL Server -> SQLite in-memory (lives as long as the open connection below)
//   2. Quartz hosted service removed (no background job during tests)
//   3. The ECB gateway replaced by a stub (no network)
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // Keeping this connection open keeps the in-memory database alive across requests.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    private sealed class FakeRatesGateway : IExternalRatesGateway
    {
        public Task<IReadOnlyList<RateDto>> GetLatestRatesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RateDto>>(new List<RateDto>
            {
                new(Currency.EUR, 1m, DateTime.UtcNow),
                new(Currency.USD, 1.10m, DateTime.UtcNow),
            });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.ConfigureTestServices(services =>
        {
            // ---- swap SQL Server for SQLite in-memory ----
            services.RemoveAll<DbContextOptions<WorldRankDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<WorldRankDbContext>>();
            services.RemoveAll<WorldRankDbContext>();
            services.AddDbContext<WorldRankDbContext>(options => options.UseSqlite(_connection));

            // ---- no background jobs while testing ----
            var quartzHostedServices = services
                .Where(d => d.ServiceType == typeof(IHostedService) &&
                            (d.ImplementationType?.FullName?.Contains("Quartz") == true ||
                             d.ImplementationFactory?.Method.ReturnType.FullName?.Contains("Quartz") == true))
                .ToList();
            foreach (var descriptor in quartzHostedServices)
                services.Remove(descriptor);

            // ---- no real HTTP calls while testing ----
            services.RemoveAll<IExternalRatesGateway>();
            services.AddSingleton<IExternalRatesGateway, FakeRatesGateway>();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Create the schema from the EF model (migrations are SQL Server-specific).
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<WorldRankDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}
