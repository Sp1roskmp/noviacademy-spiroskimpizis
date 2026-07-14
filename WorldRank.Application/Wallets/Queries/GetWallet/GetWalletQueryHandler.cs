using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Wallets.Queries.GetWallet;

public class GetWalletQueryHandler : IRequestHandler<GetWalletQuery, WalletDto?>
{
    private readonly WalletService _wallets;

    public GetWalletQueryHandler(WalletService wallets) => _wallets = wallets;

    public async Task<WalletDto?> Handle(GetWalletQuery request, CancellationToken ct)
    {
        var wallet = await _wallets.GetWalletAsync(request.PlayerId, request.Currency, ct);
        return wallet is null
            ? null
            : new WalletDto(wallet.PlayerId, wallet.Currency, wallet.Balance, wallet.IsBlocked);
    }
}
