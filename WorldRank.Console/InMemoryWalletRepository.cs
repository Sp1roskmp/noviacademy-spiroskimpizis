namespace WorldRank;

public class InMemoryWalletRepository : IWalletRepository
{
    // Dictionary to store wallets by player ID
    private readonly Dictionary<int, List<Wallet>> _walletsByPlayerId = new();

    public void Add(Wallet wallet, int playerId)
    {
        if (wallet is null)
            throw new ArgumentNullException(nameof(wallet), "Wallet cannot be null.");

        if (!_walletsByPlayerId.TryGetValue(playerId, out var wallets))
        {
            wallets = new List<Wallet>();
            _walletsByPlayerId[playerId] = wallets;
        }

        // Check if a wallet with the same currency already exists for the player
        bool currencyExists = wallets.Any(w => w.Currency == wallet.Currency);
        if (currencyExists)
            throw new InvalidOperationException($"A wallet with currency {wallet.Currency} already exists for player {playerId}.");

        wallets.Add(wallet);
    }

    public IEnumerable<Wallet> GetByPlayer(int playerId) =>
        _walletsByPlayerId.TryGetValue(playerId, out var wallets) ? wallets : Enumerable.Empty<Wallet>();
}
