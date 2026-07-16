using FluentAssertions;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;
using WorldRank.Domain.Exceptions;

namespace WorldRank.Tests.Unit.Domain;

// Domain rules are pure logic - no mocks, no database, just Arrange / Act / Assert.
public class WalletTests
{
    private static Wallet NewWallet(decimal balance = 100m, bool isBlocked = false) =>
        new(playerId: 1, Currency.EUR, balance, isBlocked);

    [Fact]
    public void Constructor_WithNegativeBalance_Throws()
    {
        var act = () => new Wallet(1, Currency.EUR, -1m);

        act.Should().Throw<InsufficientFundsException>();
    }

    [Fact]
    public void Deposit_IncreasesBalance()
    {
        var wallet = NewWallet(balance: 100m);

        wallet.Deposit(25m);

        wallet.Balance.Should().Be(125m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Deposit_WithZeroOrNegativeAmount_Throws(decimal amount)
    {
        var wallet = NewWallet();

        var act = () => wallet.Deposit(amount);

        act.Should().Throw<InvalidAmountException>();
    }

    [Fact]
    public void Deposit_OnBlockedWallet_Throws()
    {
        var wallet = NewWallet(isBlocked: true);

        var act = () => wallet.Deposit(10m);

        act.Should().Throw<WalletBlockedException>();
    }

    [Fact]
    public void Withdraw_DecreasesBalance()
    {
        var wallet = NewWallet(balance: 100m);

        wallet.Withdraw(40m);

        wallet.Balance.Should().Be(60m);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_Throws()
    {
        var wallet = NewWallet(balance: 10m);

        var act = () => wallet.Withdraw(11m);

        act.Should().Throw<InsufficientFundsException>();
    }

    [Fact]
    public void Withdraw_OnBlockedWallet_Throws()
    {
        var wallet = NewWallet(isBlocked: true);

        var act = () => wallet.Withdraw(1m);

        act.Should().Throw<WalletBlockedException>();
    }

    [Fact]
    public void ForceSubtractFunds_BypassesBlock_AndMayGoNegative()
    {
        var wallet = NewWallet(balance: 10m, isBlocked: true);

        wallet.ForceSubtractFunds(25m);

        wallet.Balance.Should().Be(-15m); // penalty/chargeback semantics
    }

    [Fact]
    public void SetBalance_Negative_Throws()
    {
        var wallet = NewWallet();

        var act = () => wallet.SetBalance(-0.01m);

        act.Should().Throw<InsufficientFundsException>();
    }

    [Fact]
    public void BlockAndUnblock_ToggleTheFlag()
    {
        var wallet = NewWallet();

        wallet.Block();
        wallet.IsBlocked.Should().BeTrue();

        wallet.Unblock();
        wallet.IsBlocked.Should().BeFalse();
    }
}
