using MediatR;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;

namespace WorldRank.Application.Wallets.AdjustBalance;

public class AdjustBalanceCommandHandler : IRequestHandler<AdjustBalanceCommand, WalletDto>
{
    private readonly FundsStrategyFactory _factory;
    private readonly WalletService _wallets;

    public AdjustBalanceCommandHandler(FundsStrategyFactory factory, WalletService wallets)
    {
        _factory = factory;
        _wallets = wallets;
    }

    public async Task<WalletDto> Handle(AdjustBalanceCommand request, CancellationToken ct)
    {
        // The factory resolves the strategy by key (Autofac IIndex) - no if/switch here.
        var strategy = _factory.GetStrategy(request.StrategyKey);

        var wallet = await _wallets.ApplyStrategyAsync(request.PlayerId, request.Currency, request.Amount, strategy, ct);

        return new WalletDto(wallet.PlayerId, wallet.Currency, wallet.Balance, wallet.IsBlocked);
    }
}
