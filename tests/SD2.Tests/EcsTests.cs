// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Simulation;

namespace SD2.Tests;

// Arch has process-global infrastructure. Do not exercise independent writers concurrently
// until thread-safety is deliberately evaluated; independent serial worlds are required now.
[CollectionDefinition("ECS", DisableParallelization = true)]
public sealed class EcsCollection { }

[Collection("ECS")]
public sealed class EcsTests
{
    private static EntityId Id(ulong value) => new(value);
    private static void Error(WorldError error, Action action) =>
        Assert.Equal(error, Assert.Throws<WorldRuleException>(action).Error);

    [Fact]
    public void FreshWorldsIndependentAndMonotonic()
    {
        using var a = SimulationWorld.Create();
        using var b = SimulationWorld.Create();
        Assert.False(a.Contains(EntityId.None));
        Assert.False(a.TryGet(Id(99), out _));
        Error(WorldError.MissingEntity, () => a.Get(EntityId.None));
        Assert.Equal(Id(1), a.Spawn());
        Assert.Equal(Id(1), b.Spawn(new(EntityKind.Player)));
        Assert.Equal(Id(2), a.Spawn());
        Assert.Equal(new[] { Id(1) }, a.Destroy(Id(1)));
        Assert.Equal(Id(3), a.Spawn());
        Assert.False(a.Contains(Id(1)));
        Assert.Equal(EntityKind.Player, b.Get(Id(1)).Spec.Kind);
        Assert.Equal(2, a.Count);
        Assert.Equal(1, b.Count);
        a.ValidateInvariants(); b.ValidateInvariants();
        a.Dispose();
        Assert.Throws<ObjectDisposedException>(() => a.Spawn());
        Assert.Throws<ObjectDisposedException>(() => a.Snapshot());
        b.ValidateInvariants();
    }

    [Fact]
    public void RestoreSparseIdsAndAllocatorNearExhaustion()
    {
        using var world = SimulationWorld.Restore([new(Id(17), default), new(Id(2), default)], ulong.MaxValue - 1);
        Assert.Equal(new[] { Id(2), Id(17) }, world.Snapshot().Select(s => s.Id));
        Assert.Equal(Id(ulong.MaxValue - 1), world.Spawn());
        Assert.Equal(ulong.MaxValue, world.NextEntityId);
        Error(WorldError.IdExhausted, () => world.Spawn());
        Assert.Equal(3, world.Count);
        world.Destroy(Id(ulong.MaxValue - 1));
        Error(WorldError.IdExhausted, () => world.Spawn());
        world.ValidateInvariants();
    }

    [Fact]
    public void RestoreRejectsInvalidStateBeforePublication()
    {
        Error(WorldError.InvalidId, () => SimulationWorld.Restore([new(EntityId.None, default)], 2));
        Error(WorldError.DuplicateId, () => SimulationWorld.Restore([new(Id(1), default), new(Id(1), default)], 2));
        Error(WorldError.InvalidAllocator, () => SimulationWorld.Restore([new(Id(1), default)], 1));
        Error(WorldError.InvalidAllocator, () => SimulationWorld.Restore([], 0));
        Error(WorldError.InvalidParent, () => SimulationWorld.Restore([new(Id(1), new(Parent: Id(2)))], 3));
        Error(WorldError.ParentCycle, () => SimulationWorld.Restore([new(Id(1), new(Parent: Id(2))), new(Id(2), new(Parent: Id(1)))], 3));
        Error(WorldError.InvalidOwner, () => SimulationWorld.Restore([new(Id(1), new(Ownership: Ownership.Explicit(Id(2)))), new(Id(2), default)], 3));
        Error(WorldError.InvalidTarget, () => SimulationWorld.Restore([new(Id(1), new(Target: Id(2)))], 3));
        Error(WorldError.InvalidAttribution, () => SimulationWorld.Restore([new(Id(1), new(Attribution: new(Id(3), default, default)))], 3));
        Error(WorldError.InvalidTeam, () => SimulationWorld.Restore([new(Id(1), new(EntityKind.Player, Team: Id(2))), new(Id(2), default)], 3));
        using var stillUsable = SimulationWorld.Create();
        Assert.Equal(Id(1), stillUsable.Spawn());
    }

    [Fact]
    public void ParentDetachReparentAndCycleRejectAtomically()
    {
        using var w = SimulationWorld.Create();
        var root = w.Spawn();
        var child = w.Spawn(new(Parent: root));
        var grandchild = w.Spawn(new(Parent: child));
        var other = w.Spawn();
        Assert.Equal(new[] { child }, w.ChildrenOf(root));
        var before = w.Snapshot();
        Error(WorldError.ParentCycle, () => w.SetParent(root, grandchild));
        Error(WorldError.ParentCycle, () => w.SetParent(child, child));
        Error(WorldError.InvalidParent, () => w.SetParent(root, Id(66)));
        Assert.Equal(before, w.Snapshot());
        w.SetParent(child, other);
        Assert.Empty(w.ChildrenOf(root));
        Assert.Equal(new[] { child }, w.ChildrenOf(other));
        w.SetParent(child, EntityId.None);
        Assert.Empty(w.ChildrenOf(other));
        Assert.Equal(new[] { grandchild, child }, w.Destroy(child));
        Assert.True(w.Contains(root));
        Assert.True(w.Contains(other));
        w.ValidateInvariants();
    }

    [Fact]
    public void CascadeUsesChildIdPostOrderAndNoTransformInheritance()
    {
        using var w = SimulationWorld.Create();
        var position = new Vec2(Fixed6.FromInt64(4), Fixed6.FromInt64(7));
        var root = w.Spawn(new(Position: position));
        var c1 = w.Spawn(new(Parent: root));
        var c2 = w.Spawn(new(Parent: root, Position: position));
        var g1 = w.Spawn(new(Parent: c1));
        w.SetPosition(root, null);
        Assert.Null(w.Get(c1).Spec.Position);
        Assert.Equal(position, w.Get(c2).Spec.Position);
        Assert.Equal(new[] { g1, c1, c2, root }, w.Destroy(root));
        Assert.Equal(0, w.Count);
        w.ValidateInvariants();
    }

    [Fact]
    public void DeepForestUsesIterativeTraversal()
    {
        const int length = 4000;
        var rows = Enumerable.Range(1, length).Reverse()
            .Select(i => new EntityState(Id((ulong)i), new(Parent: Id((ulong)(i - 1)))));
        using var w = SimulationWorld.Restore(rows, length + 1);
        Assert.Equal(Enumerable.Range(1, length).Reverse().Select(i => Id((ulong)i)), w.Destroy(Id(1)));
        Assert.Equal(0, w.Count);
        w.ValidateInvariants();
    }

    [Fact]
    public void TransferInheritanceOverrideAndHistoricalProjectile()
    {
        using var w = SimulationWorld.Create();
        var p1 = w.Spawn(new(EntityKind.Player)); var team = w.Spawn(new(EntityKind.Team));
        w.SetTeam(p1, team);
        var tower = w.Spawn(new(EntityKind.Tower, Ownership: Ownership.Explicit(p1)));
        var weapon = w.Spawn(new(EntityKind.Weapon, Parent: tower, Ownership: Ownership.Inherited));
        var snapshot = w.CaptureSource(weapon);
        var projectile = w.Spawn(new(EntityKind.Projectile, Ownership: Ownership.Explicit(snapshot.Owner), Attribution: snapshot, Target: tower));
        var p2 = w.Spawn(new(EntityKind.Player));
        Assert.Equal(Id(6), p2);
        w.SetOwnership(tower, Ownership.Explicit(p2));
        Assert.Equal(p2, w.EffectiveOwner(weapon));
        Assert.Equal(p1, w.EffectiveOwner(projectile));
        Assert.Equal(new SourceSnapshot(weapon, p1, team), w.Get(projectile).Spec.Attribution);
        w.SetOwnership(weapon, Ownership.Explicit(p1));
        Assert.Equal(p1, w.EffectiveOwner(weapon));
        w.SetOwnership(weapon, Ownership.Inherited);
        Assert.Equal(p2, w.EffectiveOwner(weapon));
        Error(WorldError.InvalidOwner, () => w.SetParent(weapon, EntityId.None));
        Assert.Equal(new[] { weapon, tower }, w.Destroy(tower));
        Assert.True(w.Contains(p1)); Assert.True(w.Contains(p2)); Assert.True(w.Contains(team));
        Assert.Equal(snapshot, w.Get(projectile).Spec.Attribution);
        Assert.Equal(EntityId.None, w.Get(projectile).Spec.Target);
        Assert.Equal(Id(7), w.Spawn());
        using var restored = SimulationWorld.Restore(w.Snapshot().Reverse(), w.NextEntityId);
        Assert.Equal(w.Snapshot(), restored.Snapshot());
        w.ValidateInvariants(); restored.ValidateInvariants();
    }

    [Fact]
    public void ExplicitPlayerAndTeamRemovalClearLiveRelationsNotHistorical()
    {
        using var w = SimulationWorld.Create();
        var t = w.Spawn(new(EntityKind.Team));
        var p = w.Spawn(new(EntityKind.Player, Team: t));
        var a = w.Spawn(new(Ownership: Ownership.Explicit(p), Target: t));
        var b = w.Spawn(new(Parent: a, Ownership: Ownership.Inherited, Target: p));
        var source = w.CaptureSource(b);
        var shot = w.Spawn(new(Attribution: source, Ownership: Ownership.Explicit(p)));
        Assert.Equal(new[] { t }, w.Destroy(t));
        Assert.Equal(EntityId.None, w.Get(p).Spec.Team);
        Assert.Equal(EntityId.None, w.Get(a).Spec.Target);
        Assert.Equal(new[] { p }, w.Destroy(p));
        Assert.Equal(EntityId.None, w.EffectiveOwner(a));
        Assert.Equal(EntityId.None, w.EffectiveOwner(b));
        Assert.Equal(EntityId.None, w.EffectiveOwner(shot));
        Assert.Equal(EntityId.None, w.Get(b).Spec.Target);
        Assert.Equal(source, w.Get(shot).Spec.Attribution);
        Assert.Equal(3, w.Count);
        w.ValidateInvariants();
    }

    [Fact]
    public void InvalidSpawnsAndRelationsDoNotConsumeIdsOrMutate()
    {
        using var w = SimulationWorld.Create();
        var p = w.Spawn(new(EntityKind.Player)); var t = w.Spawn(new(EntityKind.Team));
        var e = w.Spawn();
        var before = w.Snapshot();
        Error(WorldError.InvalidKind, () => w.Spawn(new((EntityKind)99)));
        Error(WorldError.InvalidParent, () => w.Spawn(new(Parent: Id(77))));
        Error(WorldError.ParentCycle, () => w.Spawn(new(Parent: Id(4))));
        Error(WorldError.InvalidOwner, () => w.Spawn(new(Ownership: Ownership.Inherited)));
        Error(WorldError.InvalidOwner, () => w.SetOwnership(e, Ownership.Explicit(t)));
        Error(WorldError.InvalidOwner, () => w.SetOwnership(e, new(p, true)));
        Error(WorldError.InvalidTeam, () => w.SetTeam(e, t));
        Error(WorldError.InvalidTeam, () => w.SetTeam(p, e));
        Error(WorldError.InvalidParent, () => w.SetParent(p, e));
        Error(WorldError.InvalidTarget, () => w.SetTarget(e, Id(77)));
        Error(WorldError.InvalidAttribution, () => w.Spawn(new(Attribution: new(Id(4), p, t))));
        Error(WorldError.MissingEntity, () => w.Destroy(Id(77)));
        Assert.Equal(4UL, w.NextEntityId);
        Assert.Equal(before, w.Snapshot());
        w.ValidateInvariants();
    }

    [Fact]
    public void TargetReplacementAndDetachedValuesAreSafe()
    {
        using var w = SimulationWorld.Create();
        var a = w.Spawn();
        var b = w.Spawn(new(Target: a));
        var c = w.Spawn();
        w.SetTarget(b, c);
        w.Destroy(a);
        Assert.Equal(c, w.Get(b).Spec.Target);
        var detached = w.Snapshot();
        detached[0] = default;
        Assert.True(w.Contains(b));
        w.Destroy(c);
        Assert.Equal(EntityId.None, w.Get(b).Spec.Target);
        w.ValidateInvariants();
    }

    [Fact]
    public void DeferredCommitStableAcrossInsertionAndArchetypeOrder()
    {
        var rows = new[] { new EntityState(Id(1), default), new EntityState(Id(2), new(Position: Vec2.Zero)), new EntityState(Id(3), new(Target: Id(2))) };
        using var a = SimulationWorld.Restore(rows, 4);
        using var b = SimulationWorld.Restore(rows.Reverse(), 4);
        static MutationReceipt[] Schedule(SimulationWorld w)
        {
            var visited = new HashSet<EntityId>();
            var receipts = w.VisitAndCommit((row, pending) =>
            {
                Assert.True(visited.Add(row.Id));
                Assert.Equal(3, w.Count);
                Assert.Equal(4UL, w.NextEntityId);
                if (row.Id.Value == 1) { pending.Spawn(new(Target: Id(2))); pending.Destroy(Id(2)); }
                if (row.Id.Value == 3) { pending.Spawn(new(Target: Id(2))); pending.Destroy(Id(2)); pending.Spawn(); }
            });
            Assert.Equal(3, visited.Count);
            return receipts;
        }
        var receipts = Schedule(a);
        Assert.Equal(receipts, Schedule(b));
        Assert.Equal(new[] { Id(1), Id(1), Id(3), Id(3), Id(3) }, receipts.Select(r => r.Source));
        Assert.Equal(new[] { WorldError.None, WorldError.None, WorldError.InvalidTarget, WorldError.MissingEntity, WorldError.None }, receipts.Select(r => r.Error));
        Assert.Equal(Id(4), receipts[0].Entity); Assert.Equal(Id(5), receipts[4].Entity);
        Assert.Equal(6UL, a.NextEntityId);
        Assert.Equal(EntityId.None, a.Get(Id(4)).Spec.Target);
        Assert.Equal(a.Snapshot(), b.Snapshot());
        a.ValidateInvariants(); b.ValidateInvariants();
    }

    [Fact]
    public void CallbackCannotMutateOrEscapeWriterAndFailureDiscardsQueue()
    {
        using var w = SimulationWorld.Create();
        var id = w.Spawn();
        DeferredMutations? escaped = null;
        Assert.Throws<InvalidOperationException>(() => w.VisitAndCommit((row, pending) =>
        {
            escaped = pending;
            pending.Spawn();
            Assert.Throws<InvalidOperationException>(() => w.Spawn());
            Assert.Throws<InvalidOperationException>(() => w.Destroy(id));
            Assert.Throws<InvalidOperationException>(() => w.SetTarget(id, id));
            Assert.Throws<InvalidOperationException>(() => w.VisitAndCommit((_, _) => { }));
            Assert.Throws<InvalidOperationException>(() => w.Dispose());
            throw new InvalidOperationException("cancel query");
        }));
        Assert.NotNull(escaped);
        Assert.Throws<InvalidOperationException>(() => escaped.Spawn());
        Assert.Equal(1, w.Count); Assert.Equal(2UL, w.NextEntityId);
        Assert.Equal(Id(2), w.Spawn());
        w.ValidateInvariants();
    }

    [Fact]
    public void EcsCliPrintsDeterministicFixture()
    {
        static (int, string, string) Run()
        {
            using var output = new StringWriter(); using var error = new StringWriter();
            int exit = SD2.Headless.Program.Run(["--ecs"], output, error);
            return (exit, output.ToString(), error.ToString());
        }
        var first = Run();
        Assert.Equal(first, Run());
        Assert.Equal(0, first.Item1); Assert.Empty(first.Item3);
        Assert.Contains("weapon_owner_after_transfer=6", first.Item2);
        Assert.Contains("destroy_order=4,3", first.Item2);
        Assert.Contains("deferred_commit=spawn:8,destroy:7,reject:InvalidTarget,reject:MissingEntity", first.Item2);
        Assert.EndsWith("SD2_ECS_PASS" + Environment.NewLine, first.Item2);
    }
}
