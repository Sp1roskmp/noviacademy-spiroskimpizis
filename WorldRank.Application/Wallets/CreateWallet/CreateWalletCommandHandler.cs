using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Wallets.CreateWallet;

// Domain exceptions (PlayerNotFound/DuplicateWallet/Wallet) bubble up through MediatR to the controller.
public class CreateWalletCommandHandler : IRequestHandler<CreateWalletCommand, WalletDto>
{
    private readonly WalletService _wallets;

    public CreateWalletCommandHandler(WalletService wallets) => _wallets = wallets;

    public async Task<WalletDto> Handle(CreateWalletCommand request, CancellationToken ct)
    {
        await _wallets.CreateWalletAsync(request.PlayerId, request.Currency, request.InitialBalance, ct);

        var wallet = await _wallets.GetWalletAsync(request.PlayerId, request.Currency, ct);
        return new WalletDto(wallet!.PlayerId, wallet.Currency, wallet.Balance, wallet.IsBlocked);
    }
}
