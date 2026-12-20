// SPDX-License-Identifier: Apache-2.0
using Arch.Core;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;

namespace SD2.Simulation;

internal static class Movement
{
    // One fixed step; both coordinates checked before either component is written.
    public static (Vec2 Position, MotionState Motion) Advance(Vec2 position, MotionState motion, int ticksPerSecond)
    {
        var (dx, xNext) = new RateAccumulator(ticksPerSecond, motion.RemainderX).Step(motion.VelocityPerSecond.X);
        var (dy, yNext) = new RateAccumulator(ticksPerSecond, motion.RemainderY).Step(motion.VelocityPerSecond.Y);
        return (position + new Vec2(dx, dy), motion with
        {
            RemainderX = xNext.Remainder, RemainderY = yNext.Remainder, EmitEcho = false
        });
    }
}

public sealed partial class SimulationWorld
{
    private readonly QueryDescription movers =
        new QueryDescription().WithAll<IdentityComponent, PositionComponent, MotionComponent>();

    // No external callback and no structural writes while Arch enumerates. Independent
    // component-local writes are order-independent; emitted source IDs are sorted at the barrier.
    internal EntityId[] AdvanceMovement(int ticksPerSecond)
    {
        EnsureWritable();
        var emitted = new List<EntityId>();
        queryActive = true;
        try
        {
            world.Query(in movers, (ref IdentityComponent identity, ref PositionComponent position, ref MotionComponent motion) =>
            {
                var old = motion.Value;
                var next = Movement.Advance(position.Value, old, ticksPerSecond);
                position = new(next.Position);
                motion = new(next.Motion);
                if (old.EmitEcho) emitted.Add(identity.Id);
            });
        }
        finally { queryActive = false; }

        emitted.Sort();
        return [.. emitted];
    }
}
