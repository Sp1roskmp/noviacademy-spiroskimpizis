namespace WorldRank.Application.Interfaces;

// One row of the batch fed into the MERGE upsert.
public record WalletUpsertRow(int PlayerId, string Currency, decimal Balance, bool IsBlocked);

// Application only knows the abstraction; the Dapper MERGE lives in Infrastructure.
public interface IBulkWalletUpsert
{
    Task ExecuteAsync(IEnumerable<WalletUpsertRow> rows);
}
