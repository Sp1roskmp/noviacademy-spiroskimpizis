using MediatR;
using WorldRank.Domain.Enums;

namespace WorldRank.Application.Wallets.Deposit;

public record DepositCommand(int PlayerId, Currency Currency, decimal Amount) : IRequest<WalletDto>;
