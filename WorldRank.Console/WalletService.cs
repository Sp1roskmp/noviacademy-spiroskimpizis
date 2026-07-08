using Microsoft.Extensions.Logging;
using WorldRank.Exceptions;

namespace WorldRank;

public class WalletService
{
    private readonly IWalletRepository _wallets;
    private readonly ILogger<WalletService> _logger;   // injected abstraction

    public WalletService(IWalletRepository wallets, ILogger<WalletService> logger)
    {
        _wallets = wallets;
        _logger = logger;
    }

    public void AddWallet(int playerId, Currency currency, decimal initialBalance)
    {
        _logger.LogInformation("Adding {Currency} wallet to player {PlayerId} (balance {Balance})",
            currency, playerId, initialBalance);
        try
        {
            _wallets.Add(new Wallet(currency, initialBalance), playerId);
            _logger.LogInformation("Wallet added for player {PlayerId}", playerId);
        }
        catch (WalletException ex)
        {
            _logger.LogError(ex, "Failed to add wallet for player {PlayerId}", playerId);
            throw;   // rethrow, preserving the original stack trace
        }
    }

    public void Withdraw(int playerId, Currency currency, decimal amount)
    {
        var wallet = Find(playerId, currency);
        try
        {
            wallet.Withdraw(amount);
            _logger.LogInformation("Withdrawal ok. Player {PlayerId} {Currency} balance now {Balance}",
                playerId, currency, wallet.Balance);
        }
        catch (InsufficientFundsException ex)
        {
            // domain rule broken → Warning, not Error
            _logger.LogWarning(ex, "Withdrawal denied for player {PlayerId}: has {Balance}, wanted {Requested}",
                playerId, ex.Balance, ex.Requested);
            throw;
        }
    }

    private Wallet Find(int playerId, Currency currency) =>
        _wallets.GetByPlayer(playerId).FirstOrDefault(w => w.Currency == currency)
            ?? throw new WalletException($"Player {playerId} has no {currency} wallet.");
}
