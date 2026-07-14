using Autofac;
using WorldRank.Application.Strategies;

namespace WorldRank.Application;

// Autofac module: groups the keyed strategy registrations the factory resolves from.
// Keyed-only on purpose - the plain IEnumerable<IFundsStrategy> injection that the
// console's WalletService uses keeps coming from the Microsoft DI registrations.
public class ApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<AddFundsStrategy>().Keyed<IFundsStrategy>("add");
        builder.RegisterType<SubtractFundsStrategy>().Keyed<IFundsStrategy>("subtract");
        builder.RegisterType<ForceSubtractFundsStrategy>().Keyed<IFundsStrategy>("force-subtract");

        builder.RegisterType<FundsStrategyFactory>().SingleInstance();
    }
}
