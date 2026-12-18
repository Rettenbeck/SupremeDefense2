using System.Numerics;

namespace SD2.Experiments.Determinism;

// Experimental decimal-scaled fixed point. One format, not a generic numeric framework.
public readonly record struct Fix(long Raw)
{
    public const long Scale = 1_000_000;
    public static Fix Units(long units) => new(checked(units * Scale));
    public static Fix Ratio(long numerator, long denominator) =>
        new(checked((long)((Int128)numerator * Scale / denominator)));
    public static Fix operator +(Fix a, Fix b) => new(checked(a.Raw + b.Raw));
    public static Fix operator -(Fix a, Fix b) => new(checked(a.Raw - b.Raw));
    public static Fix operator *(Fix a, Fix b) =>
        new(checked((long)((Int128)a.Raw * b.Raw / Scale)));
    public static Fix operator /(Fix a, Fix b) =>
        new(checked((long)((Int128)a.Raw * Scale / b.Raw)));
    public static Int128 SquaredDistance(Fix ax, Fix ay, Fix bx, Fix by)
    {
        Int128 dx = (Int128)ax.Raw - bx.Raw, dy = (Int128)ay.Raw - by.Raw;
        // Outside supported world envelope this may throw, deliberately, rather than wrap.
        return checked(dx * dx + dy * dy);
    }

    // Remainder uses signed truncation, always abs(remainder) < ticksPerSecond.
    public static long PerTick(long ratePerSecond, ref int remainder, int ticksPerSecond)
    {
        if (ticksPerSecond <= 0 || Math.Abs((long)remainder) >= ticksPerSecond)
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        Int128 numerator = (Int128)ratePerSecond + remainder;
        remainder = (int)(numerator % ticksPerSecond);
        return checked((long)(numerator / ticksPerSecond));
    }
}

// PCG XSH-RR 64/32; algorithm identity and state persisted. Not cryptographic.
public struct Pcg32
{
    public ulong State { get; private set; }
    public ulong Increment { get; private set; }
    public Pcg32(ulong seed, ulong stream)
    {
        if (stream > ulong.MaxValue / 2) throw new ArgumentOutOfRangeException(nameof(stream));
        State = 0;
        Increment = (stream << 1) | 1;
        Next();
        State = unchecked(State + seed);
        Next();
    }
    public static Pcg32 FromState(ulong state, ulong increment)
    {
        if ((increment & 1) == 0) throw new ArgumentException("PCG increment must be odd");
        return new Pcg32 { State = state, Increment = increment };
    }
    public uint Next()
    {
        ulong previous = State;
        State = unchecked(previous * 6364136223846793005UL + Increment);
        uint x = unchecked((uint)(((previous >> 18) ^ previous) >> 27));
        return BitOperations.RotateRight(x, (int)(previous >> 59));
    }
    public uint Bounded(uint bound)
    {
        if (bound == 0) throw new ArgumentOutOfRangeException(nameof(bound));
        uint threshold = unchecked(0U - bound) % bound;
        uint value;
        do value = Next(); while (value < threshold);
        return value % bound;
    }
}
