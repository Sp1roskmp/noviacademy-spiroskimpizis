using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;
using WorldRank.Application.Wallets.Queries.GetWallet;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;

namespace WorldRank.Tests.Unit.Handlers;

// Handler test from the lab: mocked repository (behind the service), assert the DTO mapping
// and the not-found path.
public class GetWalletQueryHandlerTests
{
    private readonly Mock<IWalletRepository> _walletRepo = new();
    private readonly Mock<ICache> _cache = new();
    private readonly GetWalletQueryHandler _handler;

    public GetWalletQueryHandlerTests()
    {
        var service = new WalletService(
            _walletRepo.Object,
            Mock.Of<IPlayerRepository>(),
            Mock.Of<IBulkWalletUpsert>(),
            _cache.Object,
            new IFundsStrategy[] { new AddFundsStrategy(), new SubtractFundsStrategy(), new ForceSubtractFundsStrategy() },
            NullLogger<WalletService>.Instance);

        _handler = new GetWalletQueryHandler(service);
    }

    [Fact]
    public async Task Handle_WalletExists_ReturnsMappedDto()
    {
        _walletRepo.Setup(r => r.GetAllWalletsByPlayerId(7, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new List<Wallet> { new(7, Currency.USD, 42.5m) });

        var dto = await _handler.Handle(new GetWalletQuery(7, Currency.USD), CancellationToken.None);

        dto.Should().NotBeNull();
        dto!.PlayerId.Should().Be(7);
        dto.Currency.Should().Be(Currency.USD);
        dto.Balance.Should().Be(42.5m);
        dto.IsBlocked.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WalletMissing_ReturnsNull()
    {
        _walletRepo.Setup(r => r.GetAllWalletsByPlayerId(7, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new List<Wallet>());

        var dto = await _handler.Handle(new GetWalletQuery(7, Currency.USD), CancellationToken.None);

        dto.Should().BeNull();
    }
}
