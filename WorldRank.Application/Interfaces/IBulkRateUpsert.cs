namespace WorldRank.Application.Interfaces;

// One row of the batch fed into the rates MERGE (same pattern as IBulkWalletUpsert from Day 5).
public record RateUpsertRow(string Currency, decimal Rate, DateTime FetchedAtUtc);

public interface IBulkRateUpsert
{
    Task ExecuteAsync(IEnumerable<RateUpsertRow> rows, CancellationToken ct = default);
}
