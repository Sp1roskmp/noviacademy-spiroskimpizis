using Autofac.Features.Indexed;
using FluentAssertions;
using WorldRank.Application.Strategies;

namespace WorldRank.Tests.Unit.Strategies;

public class FundsStrategyFactoryTests
{
    // Hand-rolled fake of Autofac's IIndex - a dictionary is all the factory needs.
    private sealed class FakeIndex : IIndex<string, IFundsStrategy>
    {
        private readonly Dictionary<string, IFundsStrategy> _map;

        public FakeIndex(Dictionary<string, IFundsStrategy> map) => _map = map;

        public IFundsStrategy this[string key] => _map[key];

        public bool TryGetValue(string key, out IFundsStrategy value) =>
            _map.TryGetValue(key, out value!);
    }

    private readonly FundsStrategyFactory _factory = new(new FakeIndex(new()
    {
        ["add"] = new AddFundsStrategy(),
        ["subtract"] = new SubtractFundsStrategy(),
        ["force-subtract"] = new ForceSubtractFundsStrategy(),
    }));

    [Theory]
    [InlineData("add", typeof(AddFundsStrategy))]
    [InlineData("subtract", typeof(SubtractFundsStrategy))]
    [InlineData("force-subtract", typeof(ForceSubtractFundsStrategy))]
    public void GetStrategy_KnownKey_ReturnsMatchingStrategy(string key, Type expected)
    {
        var strategy = _factory.GetStrategy(key);

        strategy.Should().BeOfType(expected);
    }

    [Fact]
    public void GetStrategy_UnknownKey_ThrowsWithValidOptionsListed()
    {
        var act = () => _factory.GetStrategy("banana");

        act.Should().Throw<ArgumentException>().WithMessage("*banana*");
    }
}
