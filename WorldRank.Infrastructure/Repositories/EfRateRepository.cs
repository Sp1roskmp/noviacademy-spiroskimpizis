using Microsoft.EntityFrameworkCore;
using WorldRank.Application.Interfaces;
using WorldRank.Domain.Entities;
using WorldRank.Infrastructure.Persistence.Context;

namespace WorldRank.Infrastructure.Repositories;

public class EfRateRepository : IRateRepository
{
    private readonly WorldRankDbContext _db;

    public EfRateRepository(WorldRankDbContext db) => _db = db;

    public Task<List<ExchangeRate>> GetAllAsync(CancellationToken ct = default)
    {
        // Read-only query -> skip the change tracker
        return _db.ExchangeRates.AsNoTracking()
            .OrderBy(r => r.Currency)
            .ToListAsync(ct);
    }
}
