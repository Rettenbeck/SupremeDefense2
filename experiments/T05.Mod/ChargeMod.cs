using SD2.Experiments.ModApi;

namespace SD2.Experiments.ModExample;

// Not known to the compiling host. Its type lives only in this separately built assembly.
public readonly record struct Charge(ulong Total, int PerTick);
public sealed class ChargeMod : IMod
{
    public void Register(IComponentRegistry registry)
    {
        registry.Register<Charge>("demo:charge", c =>
        {
            if (c.PerTick is < 0 or > 1000 || c.Total > ulong.MaxValue - 1_000_000)
                throw new ArgumentException("charge outside supported range");
        }, c => c with { Total = checked(c.Total + (ulong)c.PerTick) });
    }
}
