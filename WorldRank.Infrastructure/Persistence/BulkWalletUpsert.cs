using Dapper;
using Microsoft.Data.SqlClient;
using WorldRank.Application.Interfaces;

namespace WorldRank.Infrastructure.Persistence;

// Dapper-based MERGE: upserts a batch of wallets in ONE transaction.
// MATCHED (same PlayerId + Currency)  -> UPDATE balance / blocked flag
// NOT MATCHED                          -> INSERT a new wallet row
public class BulkWalletUpsert : IBulkWalletUpsert
{
    private const string Sql = @"
MERGE INTO Wallets AS target
USING (SELECT @PlayerId AS PlayerId, @Currency AS Currency) AS source
    ON target.PlayerId = source.PlayerId AND target.Currency = source.Currency
WHEN MATCHED THEN
    UPDATE SET Balance = @Balance, IsBlocked = @IsBlocked
WHEN NOT MATCHED BY TARGET THEN
    INSERT (PlayerId, Currency, Balance, IsBlocked)
    VALUES (@PlayerId, @Currency, @Balance, @IsBlocked);";

    private readonly string _connectionString;

    public BulkWalletUpsert(string connectionString) =>
        _connectionString = connectionString;

    public async Task ExecuteAsync(IEnumerable<WalletUpsertRow> rows)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        // One transaction around the whole batch: every row commits, or none do.
        await using var transaction = connection.BeginTransaction();

        // Dapper runs the MERGE once per row, binding each row's properties to @parameters.
        await connection.ExecuteAsync(Sql, rows, transaction);

        await transaction.CommitAsync();
    }
}
