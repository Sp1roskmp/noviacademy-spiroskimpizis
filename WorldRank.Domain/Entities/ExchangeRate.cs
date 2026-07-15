using WorldRank.Domain.Enums;

namespace WorldRank.Domain.Entities;

// Read-model row: how many units of Currency one EUR buys, as of FetchedAtUtc.
// Populated by the periodic sync job; one row per currency (upserted, never duplicated).
public class ExchangeRate
{
    public Currency Currency { get; set; }
    public decimal Rate { get; set; }
    public DateTime FetchedAtUtc { get; set; }
}
