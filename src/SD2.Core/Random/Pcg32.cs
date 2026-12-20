// SPDX-License-Identifier: Apache-2.0
using System.Numerics;

namespace SD2.Core.Random;

/// <summary>PCG XSH-RR 64/32. Not cryptographic. State and odd increment
/// are explicitly restorable. As a mutable value type, copying copies the stream;
/// own it by value in the world and advance that stored instance.</summary>
public struct Pcg32
{
    public const ulong MaxStream = ulong.MaxValue >> 1;
    public const string AlgorithmId = "pcg-xsh-rr-64-32-v1";
    public ulong State { get; private set; }
    public ulong Increment { get; private set; }

    public Pcg32(ulong seed, ulong stream)
    {
        if (stream > MaxStream)
            throw new ArgumentOutOfRangeException(nameof(stream));
        State = 0;
        Increment = (stream << 1) | 1;
        NextUInt32();
        State = unchecked(State + seed);
        NextUInt32();
    }

    public static Pcg32 FromState(ulong state, ulong increment)
    {
        if ((increment & 1) == 0)
            throw new ArgumentOutOfRangeException(nameof(increment), "Increment must be odd.");
        return new Pcg32 { State = state, Increment = increment };
    }

    public uint NextUInt32()
    {
        if ((Increment & 1) == 0)
            throw new InvalidOperationException("PCG stream has not been initialized.");
        ulong previous = State;
        State = unchecked(previous * 6364136223846793005UL + Increment);
        uint xorshifted = unchecked((uint)(((previous >> 18) ^ previous) >> 27));
        return BitOperations.RotateRight(xorshifted, (int)(previous >> 59));
    }

    /// <summary>Uniform value in [0, exclusiveUpperBound) using rejection sampling.</summary>
    public uint NextBounded(uint exclusiveUpperBound)
    {
        ArgumentOutOfRangeException.ThrowIfZero(exclusiveUpperBound);
        uint threshold = unchecked(0U - exclusiveUpperBound) % exclusiveUpperBound;
        uint value;
        do value = NextUInt32(); while (value < threshold);
        return value % exclusiveUpperBound;
    }
}
