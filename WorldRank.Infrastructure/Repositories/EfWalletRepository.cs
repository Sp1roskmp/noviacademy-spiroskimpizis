using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WorldRank.Application.Interfaces;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;
using WorldRank.Domain.Exceptions;
using WorldRank.Infrastructure.Persistence.Context;

namespace WorldRank.Infrastructure.Repositories;

public class EfWalletRepository : IWalletRepository
{
    private readonly WorldRankDbContext _db;
    private readonly ILogger<EfWalletRepository> _logger;

    public EfWalletRepository(WorldRankDbContext db, ILogger<EfWalletRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public void Add(Wallet wallet)
    {
        var exists = _db.Wallets.AsNoTracking()
            .Any(item => item.PlayerId == wallet.PlayerId && item.Currency == wallet.Currency);

        if (exists)
        {
            throw new DuplicateWalletException(wallet.PlayerId, wallet.Currency);
        }

        _db.Wallets.Add(wallet);
        _db.SaveChanges();
        _logger.LogInformation("Wallet created for player {PlayerId} in {Currency} with balance {Balance}", wallet.PlayerId, wallet.Currency, wallet.Balance);
    }

    public List<Wallet> GetAllWalletsByPlayerId(int playerId)
    {
        return _db.Wallets.AsNoTracking()
            .Where(item => item.PlayerId == playerId)
            .ToList();
    }

    // Returns a TRACKED entity: callers may mutate it and persist via Update().
    public Wallet GetWallet(int playerId, Currency currency)
    {
        var wallet = _db.Wallets
            .SingleOrDefault(item => item.PlayerId == playerId && item.Currency == currency);

        if (wallet is null)
        {
            throw new WalletNotFoundException(playerId, currency);
        }

        return wallet;
    }

    public void Update(Wallet wallet)
    {
        // The wallet is already tracked (loaded via GetWallet); the change tracker
        // diffs its state and SaveChanges emits the UPDATE.
        _db.SaveChanges();
        _logger.LogInformation("Player {PlayerId} {Currency} wallet persisted (balance {Balance})", wallet.PlayerId, wallet.Currency, wallet.Balance);
    }

    public void UpdateBalance(int playerId, Currency currency, decimal newBalance)
    {
        GetWallet(playerId, currency).SetBalance(newBalance);
        _db.SaveChanges();
        _logger.LogInformation("Player {PlayerId} {Currency} wallet balance set to {Balance}", playerId, currency, newBalance);
    }

    public void Deposit(int playerId, Currency currency, decimal amount)
    {
        var wallet = GetWallet(playerId, currency);
        wallet.Deposit(amount);       // state: Modified
        _db.SaveChanges();            //  -> UPDATE
        _logger.LogInformation("Deposited {Amount} to player {PlayerId} {Currency} wallet (balance {Balance})", amount, playerId, currency, wallet.Balance);
    }

    public void Withdraw(int playerId, Currency currency, decimal amount)
    {
        var wallet = GetWallet(playerId, currency);
        wallet.Withdraw(amount);
        _db.SaveChanges();
        _logger.LogInformation("Withdrew {Amount} from player {PlayerId} {Currency} wallet (balance {Balance})", amount, playerId, currency, wallet.Balance);
    }

    public void Block(int playerId, Currency currency)
    {
        GetWallet(playerId, currency).Block();
        _db.SaveChanges();
        _logger.LogInformation("Player {PlayerId} {Currency} wallet blocked", playerId, currency);
    }

    public void Unblock(int playerId, Currency currency)
    {
        GetWallet(playerId, currency).Unblock();
        _db.SaveChanges();
        _logger.LogInformation("Player {PlayerId} {Currency} wallet unblocked", playerId, currency);
    }
}
