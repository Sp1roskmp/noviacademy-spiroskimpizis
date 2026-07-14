using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;

namespace WorldRank.Application.Interfaces;

public interface IWalletRepository
{
    Task AddAsync(Wallet wallet, CancellationToken ct = default);

    Task<List<Wallet>> GetAllWalletsByPlayerId(int playerId, CancellationToken ct = default);

    Task <Wallet> GetWalletAsync(int playerId, Currency currency, CancellationToken ct = default);

    // Persist changes made to a wallet returned by GetWallet (e.g. by a funds strategy).
    Task UpdateAsync(Wallet wallet, CancellationToken ct = default);

    Task UpdateBalanceAsync(int playerId, Currency currency, decimal newBalance, CancellationToken ct = default);

    Task DepositAsync(int playerId, Currency currency, decimal amount, CancellationToken ct = default);

    Task WithdrawAsync(int playerId, Currency currency, decimal amount, CancellationToken ct = default);

    Task BlockAsync(int playerId, Currency currency, CancellationToken ct = default);

    Task UnblockAsync(int playerId, Currency currency, CancellationToken ct = default);
}
