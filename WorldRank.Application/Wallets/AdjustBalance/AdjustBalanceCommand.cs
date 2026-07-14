using MediatR;
using WorldRank.Domain.Enums;

namespace WorldRank.Application.Wallets.AdjustBalance;

// One command, any funds operation: the StrategyKey picks the behaviour at runtime.
public record AdjustBalanceCommand(int PlayerId, Currency Currency, decimal Amount, string StrategyKey) : IRequest<WalletDto>;
