using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Wallets.Deposit;

public class DepositCommandHandler : IRequestHandler<DepositCommand, WalletDto>
{
    private readonly WalletService _wallets;

    public DepositCommandHandler(WalletService wallets) => _wallets = wallets;

    public async Task<WalletDto> Handle(DepositCommand request, CancellationToken ct)
    {
        var wallet = await _wallets.DepositAsync(request.PlayerId, request.Currency, request.Amount, ct);
        return new WalletDto(wallet.PlayerId, wallet.Currency, wallet.Balance, wallet.IsBlocked);
    }
}
