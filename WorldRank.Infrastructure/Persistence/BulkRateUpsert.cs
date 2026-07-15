using Dapper;
using Microsoft.Data.SqlClient;
using WorldRank.Application.Interfaces;

namespace WorldRank.Infrastructure.Persistence;

// Dapper MERGE (same pattern as Day 5's BulkWalletUpsert): one row per currency,
// updated when it exists, inserted when it does not - never duplicated.
public class BulkRateUpsert : IBulkRateUpsert
{
    private const string Sql = @"
MERGE INTO ExchangeRates AS target
USING (SELECT @Currency AS Currency) AS source
    ON target.Currency = source.Currency
WHEN MATCHED THEN
    UPDATE SET Rate = @Rate, FetchedAtUtc = @FetchedAtUtc
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Currency, Rate, FetchedAtUtc)
    VALUES (@Currency, @Rate, @FetchedAtUtc);";

    private readonly string _connectionString;

    public BulkRateUpsert(string connectionString) =>
        _connectionString = connectionString;

    public async Task ExecuteAsync(IEnumerable<RateUpsertRow> rows, CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        // One transaction around the whole batch: every rate commits, or none do.
        await using var transaction = connection.BeginTransaction();

        await connection.ExecuteAsync(new CommandDefinition(Sql, rows, transaction, cancellationToken: ct));

        await transaction.CommitAsync(ct);
    }
}
