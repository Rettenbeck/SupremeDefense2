// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Simulation;

namespace SD2.Headless;

internal static class EcsDemo
{
    internal static void Run(TextWriter output)
    {
        output.WriteLine("Supreme Defense 2 - ECS Foundation (01.2)");
        output.WriteLine("Entity lifecycle demonstration; no gameplay or tick loop yet.");
        using var world = SimulationWorld.Create();
        var player1 = world.Spawn(new(EntityKind.Player));
        var team = world.Spawn(new(EntityKind.Team));
        world.SetTeam(player1, team);
        var tower = world.Spawn(new(EntityKind.Tower, Ownership: Ownership.Explicit(player1),
            Position: new Vec2(Fixed6.FromInt64(10), Fixed6.FromInt64(20))));
        var weapon = world.Spawn(new(EntityKind.Weapon, Parent: tower, Ownership: Ownership.Inherited));
        var source = world.CaptureSource(weapon);
        var projectile = world.Spawn(new(EntityKind.Projectile, Ownership: Ownership.Explicit(source.Owner),
            Target: tower, Attribution: source));
        var player2 = world.Spawn(new(EntityKind.Player, Team: team));
        Check(world.Snapshot().Select(row => row.Id.Value).SequenceEqual(new ulong[] { 1, 2, 3, 4, 5, 6 }));
        output.WriteLine($"created=player:{player1},team:{team},tower:{tower},weapon:{weapon},projectile:{projectile},player:{player2}");
        output.WriteLine("weapon_parent=" + world.Get(weapon).Spec.Parent);
        output.WriteLine("weapon_owner_before=" + world.EffectiveOwner(weapon));

        world.SetOwnership(tower, Ownership.Explicit(player2));
        Check(world.EffectiveOwner(weapon) == player2 && world.EffectiveOwner(projectile) == player1 &&
              world.Get(projectile).Spec.Attribution == source && world.Get(weapon).Spec.Position is null);
        output.WriteLine("weapon_owner_after_transfer=" + world.EffectiveOwner(weapon));
        output.WriteLine("projectile_owner=" + world.EffectiveOwner(projectile));
        output.WriteLine($"projectile_source_snapshot=source:{source.Source},owner:{source.Owner},team:{source.Team}");

        var destroyed = world.Destroy(tower);
        Check(destroyed.SequenceEqual(new[] { weapon, tower }));
        Check(world.Contains(projectile) && world.Contains(player1) && world.Contains(player2) &&
              world.Contains(team) && world.Get(projectile).Spec.Attribution == source &&
              world.Get(projectile).Spec.Target.IsNone);
        output.WriteLine("destroy_order=" + string.Join(",", destroyed));
        output.WriteLine("projectile_alive=true");
        output.WriteLine("projectile_target=none");
        output.WriteLine("players_alive=true");

        var next = world.Spawn();
        Check(next.Value == 7);
        output.WriteLine("next_spawn_id=" + next);
        world.ValidateInvariants();

        using var restored = SimulationWorld.Restore(world.Snapshot().Reverse(), world.NextEntityId);
        using var independent = SimulationWorld.Create();
        Check(restored.Snapshot().SequenceEqual(world.Snapshot()) && independent.Spawn().Value == 1);
        Check(independent.Count == 1 && world.Count == 5);
        output.WriteLine("world_isolation=ok");
        output.WriteLine("explicit_id_restore=ok");

        static MutationReceipt[] Schedule(SimulationWorld simulation) => simulation.VisitAndCommit((state, pending) =>
        {
            if (state.Id.Value is 1 or 6)
            {
                pending.Spawn(new(EntityKind.Generic, Target: new EntityId(7)));
                Check(simulation.Contains(new EntityId(7)) && simulation.NextEntityId == 8);
                pending.Destroy(new EntityId(7));
            }
        });
        var receipts = Schedule(world);
        var reverseReceipts = Schedule(restored);
        Check(receipts.SequenceEqual(reverseReceipts) && world.Snapshot().SequenceEqual(restored.Snapshot()));
        Check(receipts.Length == 4 && receipts[0].Succeeded && receipts[0].Entity.Value == 8 &&
              receipts[1].Succeeded && receipts[2].Error == WorldError.InvalidTarget &&
              receipts[3].Error == WorldError.MissingEntity && world.NextEntityId == 9 &&
              world.Get(new EntityId(8)).Spec.Target.IsNone);
        world.ValidateInvariants();
        restored.ValidateInvariants();
        output.WriteLine("deferred_commit=spawn:8,destroy:7,reject:InvalidTarget,reject:MissingEntity");
        output.WriteLine("invariants=ok");
        output.WriteLine("SD2_ECS_PASS");
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("ECS fixture invariant failed.");
    }
}
