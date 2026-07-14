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

    public async Task AddAsync(Wallet wallet, CancellationToken ct = default)
    {
        var exists = await _db.Wallets.AsNoTracking()
            .AnyAsync(item => item.PlayerId == wallet.PlayerId && item.Currency == wallet.Currency, ct);

        if (exists)
        {
            throw new DuplicateWalletException(wallet.PlayerId, wallet.Currency);
        }

        _db.Wallets.Add(wallet);              // state: Added
        await _db.SaveChangesAsync(ct);       //  -> INSERT
        _logger.LogInformation("Wallet created for player {PlayerId} in {Currency} with balance {Balance}", wallet.PlayerId, wallet.Currency, wallet.Balance);
    }

    public async Task<List<Wallet>> GetAllWalletsByPlayerId(int playerId, CancellationToken ct = default)
    {
        // Read-only query -> skip the change tracker
        return await _db.Wallets.AsNoTracking()
            .Where(item => item.PlayerId == playerId)
            .ToListAsync(ct);
    }

    // Returns a TRACKED entity: callers may mutate it and persist via UpdateAsync().
    public async Task<Wallet> GetWalletAsync(int playerId, Currency currency, CancellationToken ct = default)
    {
        var wallet = await _db.Wallets
            .SingleOrDefaultAsync(item => item.PlayerId == playerId && item.Currency == currency, ct);

        if (wallet is null)
        {
            throw new WalletNotFoundException(playerId, currency);
        }

        return wallet;
    }

    public async Task UpdateAsync(Wallet wallet, CancellationToken ct = default)
    {
        // The wallet is already tracked (loaded via GetWalletAsync); the change tracker
        // diffs its state and SaveChanges emits the UPDATE.
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Player {PlayerId} {Currency} wallet persisted (balance {Balance})", wallet.PlayerId, wallet.Currency, wallet.Balance);
    }

    public async Task UpdateBalanceAsync(int playerId, Currency currency, decimal newBalance, CancellationToken ct = default)
    {
        var wallet = await GetWalletAsync(playerId, currency, ct);
        wallet.SetBalance(newBalance);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Player {PlayerId} {Currency} wallet balance set to {Balance}", playerId, currency, newBalance);
    }

    public async Task DepositAsync(int playerId, Currency currency, decimal amount, CancellationToken ct = default)
    {
        var wallet = await GetWalletAsync(playerId, currency, ct);
        wallet.Deposit(amount);               // state: Modified
        await _db.SaveChangesAsync(ct);       //  -> UPDATE
        _logger.LogInformation("Deposited {Amount} to player {PlayerId} {Currency} wallet (balance {Balance})", amount, playerId, currency, wallet.Balance);
    }

    public async Task WithdrawAsync(int playerId, Currency currency, decimal amount, CancellationToken ct = default)
    {
        var wallet = await GetWalletAsync(playerId, currency, ct);
        wallet.Withdraw(amount);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Withdrew {Amount} from player {PlayerId} {Currency} wallet (balance {Balance})", amount, playerId, currency, wallet.Balance);
    }

    public async Task BlockAsync(int playerId, Currency currency, CancellationToken ct = default)
    {
        var wallet = await GetWalletAsync(playerId, currency, ct);
        wallet.Block();
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Player {PlayerId} {Currency} wallet blocked", playerId, currency);
    }

    public async Task UnblockAsync(int playerId, Currency currency, CancellationToken ct = default)
    {
        var wallet = await GetWalletAsync(playerId, currency, ct);
        wallet.Unblock();
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Player {PlayerId} {Currency} wallet unblocked", playerId, currency);
    }
}
