using System.Diagnostics;
using Quartz;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Rates.Queries.GetRates;

namespace WorldRank.API.Jobs;

// The Day 8 pipeline: Quartz trigger -> HTTP gateway -> parse -> Dapper MERGE -> cache refresh.
// DisallowConcurrentExecution: if a run overlaps the next trigger, Quartz waits instead of
// running two copies of the job at once.
[DisallowConcurrentExecution]
public class RatesSyncJob : IJob
{
    private readonly IExternalRatesGateway _gateway;
    private readonly IBulkRateUpsert _bulkRateUpsert;
    private readonly ICache _cache;
    private readonly ILogger<RatesSyncJob> _logger;

    public RatesSyncJob(
        IExternalRatesGateway gateway,
        IBulkRateUpsert bulkRateUpsert,
        ICache cache,
        ILogger<RatesSyncJob> logger)
    {
        _gateway = gateway;
        _bulkRateUpsert = bulkRateUpsert;
        _cache = cache;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("RatesSyncJob started");
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var rates = await _gateway.GetLatestRatesAsync(context.CancellationToken);
            _logger.LogInformation("RatesSyncJob fetched {Count} rates", rates.Count);

            var rows = rates
                .Select(r => new RateUpsertRow(r.Currency.ToString(), r.Rate, r.FetchedAtUtc))
                .ToList();

            await _bulkRateUpsert.ExecuteAsync(rows, context.CancellationToken);

            // The cached read is stale now - next GET /api/rates rebuilds it from the DB.
            await _cache.RemoveAsync(GetRatesQueryHandler.CacheKey, context.CancellationToken);

            _logger.LogInformation("RatesSyncJob completed: {Count} rates upserted in {ElapsedMs}ms",
                rows.Count, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RatesSyncJob failed after {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            // Quartz-specific wrapper: swallow-and-report so the scheduler stays healthy;
            // refireImmediately:false means "wait for the next scheduled trigger".
            throw new JobExecutionException(ex, refireImmediately: false);
        }
    }
}
