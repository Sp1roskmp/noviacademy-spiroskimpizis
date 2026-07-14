using MediatR;
using WorldRank.Domain.Enums;

namespace WorldRank.Application.Wallets.Queries.GetWallet;

public record GetWalletQuery(int PlayerId, Currency Currency) : IRequest<WalletDto?>;
