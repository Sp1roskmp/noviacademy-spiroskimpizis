using FluentAssertions;
using WorldRank.Application.Strategies;
using WorldRank.Domain.Entities;
using WorldRank.Domain.Enums;
using WorldRank.Domain.Exceptions;

namespace WorldRank.Tests.Unit.Strategies;

// Strategies are pure logic over the Wallet - the lab's "no mocks needed" tests.

public class AddFundsStrategyTests
{
    private readonly AddFundsStrategy _strategy = new();

    [Fact]
    public void Operation_IsAdd() => _strategy.Operation.Should().Be(FundsOperation.Add);

    [Fact]
    public void Execute_IncreasesBalance()
    {
        var wallet = new Wallet(1, Currency.EUR, 100m);

        _strategy.Execute(wallet, 50m);

        wallet.Balance.Should().Be(150m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Execute_ZeroOrNegative_Throws(decimal amount)
    {
        var wallet = new Wallet(1, Currency.EUR, 100m);

        var act = () => _strategy.Execute(wallet, amount);

        act.Should().Throw<InvalidAmountException>();
    }
}

public class SubtractFundsStrategyTests
{
    private readonly SubtractFundsStrategy _strategy = new();

    [Fact]
    public void Operation_IsSubtract() => _strategy.Operation.Should().Be(FundsOperation.Subtract);

    [Fact]
    public void Execute_DecreasesBalance()
    {
        var wallet = new Wallet(1, Currency.EUR, 100m);

        _strategy.Execute(wallet, 30m);

        wallet.Balance.Should().Be(70m);
    }

    [Fact]
    public void Execute_InsufficientFunds_Throws()
    {
        var wallet = new Wallet(1, Currency.EUR, 10m);

        var act = () => _strategy.Execute(wallet, 10.01m);

        act.Should().Throw<InsufficientFundsException>();
    }

    [Fact]
    public void Execute_OnBlockedWallet_Throws()
    {
        var wallet = new Wallet(1, Currency.EUR, 100m, isBlocked: true);

        var act = () => _strategy.Execute(wallet, 1m);

        act.Should().Throw<WalletBlockedException>();
    }
}

public class ForceSubtractFundsStrategyTests
{
    private readonly ForceSubtractFundsStrategy _strategy = new();

    [Fact]
    public void Operation_IsForceSubtract() => _strategy.Operation.Should().Be(FundsOperation.ForceSubtract);

    [Fact]
    public void Execute_MayDriveBalanceNegative_EvenWhenBlocked()
    {
        var wallet = new Wallet(1, Currency.EUR, 20m, isBlocked: true);

        _strategy.Execute(wallet, 50m);

        wallet.Balance.Should().Be(-30m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Execute_ZeroOrNegative_Throws(decimal amount)
    {
        var wallet = new Wallet(1, Currency.EUR, 20m);

        var act = () => _strategy.Execute(wallet, amount);

        act.Should().Throw<InvalidAmountException>();
    }
}
