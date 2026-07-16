using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Services;
using WorldRank.Application.Strategies;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;

namespace WorldRank.Tests.Unit.Services;

// The Day 6 caching rules, proven with mocks: cache-aside on reads,
// write-through invalidation on writes. Moq's Verify asserts the INTERACTIONS.
public class WalletServiceTests
{
    private readonly Mock<IWalletRepository> _walletRepo = new();
    private readonly Mock<IPlayerRepository> _playerRepo = new();
    private readonly Mock<IBulkWalletUpsert> _bulkUpsert = new();
    private readonly Mock<ICache> _cache = new();
    private readonly WalletService _service;

    public WalletServiceTests()
    {
        _service = new WalletService(
            _walletRepo.Object,
            _playerRepo.Object,
            _bulkUpsert.Object,
            _cache.Object,
            new IFundsStrategy[] { new AddFundsStrategy(), new SubtractFundsStrategy(), new ForceSubtractFundsStrategy() },
            NullLogger<WalletService>.Instance);
    }

    [Fact]
    public async Task GetWalletAsync_CacheHit_NeverTouchesTheRepository()
    {
        var cached = new Wallet(1, Currency.EUR, 100m);
        _cache.Setup(c => c.GetAsync<Wallet>("wallet:1:EUR", It.IsAny<CancellationToken>()))
              .ReturnsAsync(cached);

        var result = await _service.GetWalletAsync(1, Currency.EUR);

        result.Should().BeSameAs(cached);
        _walletRepo.Verify(r => r.GetAllWalletsByPlayerId(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetWalletAsync_CacheMiss_QueriesDbAndPopulatesCache()
    {
        var wallet = new Wallet(1, Currency.EUR, 100m);
        _cache.Setup(c => c.GetAsync<Wallet>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((Wallet?)null);
        _walletRepo.Setup(r => r.GetAllWalletsByPlayerId(1, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new List<Wallet> { wallet });

        var result = await _service.GetWalletAsync(1, Currency.EUR);

        result.Should().BeSameAs(wallet);
        _cache.Verify(c => c.SetAsync("wallet:1:EUR", wallet, TimeSpan.FromSeconds(60), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetWalletAsync_MissAndNotInDb_ReturnsNull_AndCachesNothing()
    {
        _cache.Setup(c => c.GetAsync<Wallet>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((Wallet?)null);
        _walletRepo.Setup(r => r.GetAllWalletsByPlayerId(1, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new List<Wallet>());

        var result = await _service.GetWalletAsync(1, Currency.EUR);

        result.Should().BeNull();
        _cache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<Wallet>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DepositAsync_InvalidatesWalletAndListKeys()
    {
        _walletRepo.Setup(r => r.GetWalletAsync(1, Currency.EUR, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new Wallet(1, Currency.EUR, 150m));

        await _service.DepositAsync(1, Currency.EUR, 50m);

        _walletRepo.Verify(r => r.DepositAsync(1, Currency.EUR, 50m, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync("wallet:1:EUR", It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync("wallets:1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApplyStrategyAsync_ExecutesStrategy_Persists_AndInvalidates()
    {
        var wallet = new Wallet(1, Currency.EUR, 100m);
        _walletRepo.Setup(r => r.GetWalletAsync(1, Currency.EUR, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(wallet);

        var result = await _service.ApplyStrategyAsync(1, Currency.EUR, 25m, new AddFundsStrategy());

        result.Balance.Should().Be(125m);
        _walletRepo.Verify(r => r.UpdateAsync(wallet, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync("wallet:1:EUR", It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync("wallets:1", It.IsAny<CancellationToken>()), Times.Once);
    }
}
