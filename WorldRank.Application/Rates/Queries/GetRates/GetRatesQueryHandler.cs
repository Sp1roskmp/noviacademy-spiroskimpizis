using MediatR;
using Microsoft.Extensions.Logging;
using WorldRank.Application.Interfaces;

namespace WorldRank.Application.Rates.Queries.GetRates;

public class GetRatesQueryHandler : IRequestHandler<GetRatesQuery, List<RateDto>>
{
    public const string CacheKey = "rates:all";

    private readonly IRateRepository _rates;
    private readonly ICache _cache;
    private readonly ILogger<GetRatesQueryHandler> _logger;

    public GetRatesQueryHandler(IRateRepository rates, ICache cache, ILogger<GetRatesQueryHandler> logger)
    {
        _rates = rates;
        _cache = cache;
        _logger = logger;
    }

    // CACHE-ASIDE read (Day 6 pattern); the sync job invalidates the key after every upsert.
    public async Task<List<RateDto>> Handle(GetRatesQuery request, CancellationToken ct)
    {
        var cached = await _cache.GetAsync<List<RateDto>>(CacheKey, ct);
        if (cached is not null)
        {
            _logger.LogInformation("Cache HIT for {Key}", CacheKey);
            return cached;
        }

        _logger.LogInformation("Cache MISS for {Key} — querying the database", CacheKey);
        var rates = (await _rates.GetAllAsync(ct))
            .Select(r => new RateDto(r.Currency, r.Rate, r.FetchedAtUtc))
            .ToList();

        await _cache.SetAsync(CacheKey, rates, TimeSpan.FromSeconds(60), ct);
        return rates;
    }
}
