using Autofac.Features.Indexed;

namespace WorldRank.Application.Strategies;

// Factory pattern over Autofac keyed registrations: IIndex<TKey, TService> is a
// container-maintained lookup, so adding a new strategy is one class + one keyed
// registration - no if/switch anywhere (Day 7 rule).
public class FundsStrategyFactory
{
    private readonly IIndex<string, IFundsStrategy> _strategies;

    public FundsStrategyFactory(IIndex<string, IFundsStrategy> strategies) =>
        _strategies = strategies;

    public virtual IFundsStrategy GetStrategy(string key)
    {
        if (!_strategies.TryGetValue(key, out var strategy))
            throw new ArgumentException($"Unknown strategy: '{key}'. Valid: add, subtract, force-subtract.");

        return strategy;
    }
}
