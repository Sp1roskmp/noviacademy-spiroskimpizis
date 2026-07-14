using WorldRank.Domain.Enums;

namespace WorldRank.Application.Wallets;

public record WalletDto(int PlayerId, Currency Currency, decimal Balance, bool IsBlocked);
