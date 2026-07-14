using MediatR;
using WorldRank.Domain.Enums;

namespace WorldRank.Application.Wallets.CreateWallet;

public record CreateWalletCommand(int PlayerId, Currency Currency, decimal InitialBalance) : IRequest<WalletDto>;
