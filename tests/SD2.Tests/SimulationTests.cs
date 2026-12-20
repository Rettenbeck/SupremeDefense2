// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Simulation;

namespace SD2.Tests;

[Collection("ECS")]
public sealed class SimulationTests
{
    private static EntityId Id(ulong n) => new(n);
    private static Tick T(ulong n) => new(n);
    private static Vec2 V(long x, long y) => new(Fixed6.FromInt64(x), Fixed6.FromInt64(y));

    private static EntityState[] Initial() =>
    [
        new(Id(1), new(EntityKind.Player, Team: Id(2))),
        new(Id(2), new(EntityKind.Team)),
        new(Id(3), new(Ownership: Ownership.Explicit(Id(1)), Position: V(10, 20))),
        new(Id(4), new(EntityKind.Player, Team: Id(2))),
        new(Id(5), new(Ownership: Ownership.Explicit(Id(4)), Position: V(-2, 3)))
    ];
    private static SimulationMatch Start(ulong seed = 42) => SimulationMatch.Start(seed, Initial(), 6);
    private static DeployMarkerCommand Deploy(bool echo = false) => new(Id(1), Id(3), V(1, 0), echo);
    private static CommandBatch B(ulong tick, params SequencedCommand[] commands) => new(T(tick), commands);
    private static EntityState Inspect(SimulationFrame frame, ulong id)
    {
        Assert.True(frame.TryInspect(Id(id), out var entity));
        return entity;
    }
    private sealed record UnexpectedCommand() : SampleCommand(Id(1), Id(3));

    [Fact]
    public void BatchWholeShapeIsValidatedBeforeAnyCommand()
    {
        using var match = Start();
        using var clean = Start();
        var initial = match.CurrentFrame;
        var valid = new SequencedCommand(1, Deploy());
        var cases = new (CommandBatch? Batch, BatchError Expected)[]
        {
            (null, BatchError.MissingBatch),
            (B(0, valid), BatchError.WrongTick),
            (B(2, valid), BatchError.WrongTick),
            (B(1, valid, new(1, Deploy())), BatchError.InvalidSequence),
            (B(1, new(2, Deploy()), valid), BatchError.InvalidSequence),
            (B(1, new SequencedCommand(0, Deploy())), BatchError.InvalidSequence),
            (B(1, valid, new(2, null)), BatchError.UnsupportedCommand),
            (B(1, valid, new(2, new UnexpectedCommand())), BatchError.UnsupportedCommand)
        };
        foreach (var (batch, error) in cases)
        {
            var result = match.Step(batch);
            Assert.False(result.Committed);
            Assert.Equal(error, result.Error);
            Assert.Same(initial, result.Frame);
            Assert.Same(initial, match.CurrentFrame);
            Assert.Empty(result.Commands);
            Assert.Empty(result.System);
        }
        var good = B(1, valid, new(10, new DeployMarkerCommand(Id(4), Id(5), Vec2.Zero)));
        var step = match.Step(good);
        Assert.True(step.Committed);
        Assert.Equal(clean.Step(good).Frame.StateHash, step.Frame.StateHash);
        Assert.Equal(BatchError.WrongTick, match.Step(good).Error);
        Assert.Same(step.Frame, match.CurrentFrame);
    }

    [Fact]
    public void SixHundredEmptyBatchesMoveExactlyTwentySeconds()
    {
        var velocity = new Vec2(Fixed6.Parse("1.000001"), Fixed6.Parse("-1.000001"));
        using var match = SimulationMatch.Start(42,
            [new(Id(1), new(Position: V(0, 0), Motion: new MotionState(velocity)))], 2);
        Assert.Equal(Tick.Zero, match.CurrentFrame.Tick);
        var startHash = match.CurrentFrame.StateHash;
        for (ulong tick = 1; tick <= 600; tick++)
        {
            var result = match.Step(CommandBatch.Empty(T(tick)));
            Assert.True(result.Committed);
            Assert.Equal(T(tick), result.Frame.Tick);
            Assert.Empty(result.Commands);
            Assert.Empty(result.System);
        }
        var frame = match.CurrentFrame;
        var entity = Inspect(frame, 1);
        Assert.Equal(new Vec2(Fixed6.Parse("20.00002"), Fixed6.Parse("-20.00002")), entity.Spec.Position);
        Assert.Equal(0, entity.Spec.Motion!.Value.RemainderX);
        Assert.Equal(0, entity.Spec.Motion!.Value.RemainderY);
        Assert.Equal(2UL, frame.NextEntityId);
        Assert.NotEqual(startHash, frame.StateHash);
    }

    [Fact]
    public void ConfigurablePositiveTickRateAndSignedRest()
    {
        var motion = new MotionState(new Vec2(new Fixed6(8), new Fixed6(-8)), 3, -3);
        using var match = SimulationMatch.Start(1, [new(Id(1), new(Position: Vec2.Zero, Motion: motion))], 2, 7);
        var first = match.Step(B(1)).Frame;
        Assert.Equal(new Vec2(new Fixed6(1), new Fixed6(-1)), Inspect(first, 1).Spec.Position);
        Assert.Equal(4, Inspect(first, 1).Spec.Motion!.Value.RemainderX);
        Assert.Equal(-4, Inspect(first, 1).Spec.Motion!.Value.RemainderY);
        Assert.Equal(7, first.TicksPerSecond);
        Assert.Throws<ArgumentOutOfRangeException>(() => SimulationMatch.Start(1, [], 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SimulationMatch.Start(1,
            [new(Id(1), new(Position: Vec2.Zero, Motion: motion with { RemainderX = 7 }))], 2, 7));
    }

    [Fact]
    public void RejectedCommandsHaveNoSideEffectsRelativeToEmptyBatch()
    {
        using var match = Start();
        using var clean = Start();
        var input = B(1,
            new(1, new DeployMarkerCommand(Id(2), Id(3), Vec2.Zero)),
            new(2, new DeployMarkerCommand(Id(1), Id(99), Vec2.Zero)),
            new(3, new DeployMarkerCommand(Id(4), Id(3), Vec2.Zero)),
            new(4, new RemoveMarkerCommand(Id(1), Id(3))),
            new(5, new DeployMarkerCommand(Id(1), Id(3), new Vec2(Fixed6.MaxValue, Fixed6.Zero))));
        var frame = match.CurrentFrame;
        var result = match.Step(input);
        Assert.True(result.Committed);
        Assert.Equal(new[] { CommandError.InvalidActor, CommandError.MissingSource, CommandError.Unauthorized,
            CommandError.WrongKind, CommandError.PositionOverflow }, result.Commands.Select(c => c.Error));
        Assert.All(result.Commands, c => Assert.Equal(EntityId.None, c.Entity));
        Assert.Equal(clean.Step(B(1)).Frame.StateHash, result.Frame.StateHash);
        Assert.Equal(frame.Random, result.Frame.Random);
        Assert.Equal(frame.NextEntityId, result.Frame.NextEntityId);
        Assert.Equal(frame.Entities, result.Frame.Entities);
    }

    [Fact]
    public void FirstValidCompetingDeployWinsAndDoesNotAdvanceRngForRejection()
    {
        using var match = Start();
        using var clean = Start();
        var valid = Deploy();
        var result = match.Step(B(1, new(1, new DeployMarkerCommand(Id(4), Id(3), Vec2.Zero)),
            new(2, valid), new(3, valid with { Offset = V(100, 100) })));
        Assert.Equal(new[] { CommandError.Unauthorized, CommandError.None, CommandError.SourceAlreadyUsed },
            result.Commands.Select(c => c.Error));
        Assert.Equal(Id(6), result.Commands[1].Entity);
        Assert.Equal(7UL, result.Frame.NextEntityId);
        var expected = clean.Step(B(1, new SequencedCommand(2, valid))).Frame;
        Assert.Equal(expected.Random, result.Frame.Random);
        Assert.Equal(expected.StateHash, result.Frame.StateHash);
        Assert.Equal(expected.Entities, result.Frame.Entities);
    }

    [Fact]
    public void FirstMovementOverflowAndExhaustedAllocatorRejectWithoutRngChange()
    {
        var rows = Initial();
        rows[2] = rows[2] with { Spec = rows[2].Spec with { Position = new Vec2(Fixed6.MaxValue, Fixed6.Zero) } };
        using var near = SimulationMatch.Start(42, rows, 6);
        var first = near.CurrentFrame;
        var result = near.Step(B(1, new SequencedCommand(1, Deploy() with { Offset = Vec2.Zero })));
        Assert.Equal(CommandError.PositionOverflow, Assert.Single(result.Commands).Error);
        Assert.Equal(first.Random, result.Frame.Random);
        Assert.Equal(6UL, result.Frame.NextEntityId);
        using var exhausted = SimulationMatch.Start(42, Initial(), ulong.MaxValue);
        first = exhausted.CurrentFrame;
        result = exhausted.Step(B(1, new SequencedCommand(1, Deploy())));
        Assert.Equal(CommandError.IdExhausted, Assert.Single(result.Commands).Error);
        Assert.Equal(first.Random, result.Frame.Random);
        Assert.Equal(ulong.MaxValue, result.Frame.NextEntityId);
        Assert.Equal(first.Entities, result.Frame.Entities);
    }

    [Fact]
    public void MissingPositionRejectsBeforeAnySpawn()
    {
        var rows = Initial();
        rows[2] = rows[2] with { Spec = rows[2].Spec with { Position = null } };
        using var match = SimulationMatch.Start(42, rows, 6);
        var start = match.CurrentFrame;
        var result = match.Step(B(1, new SequencedCommand(1, Deploy())));
        Assert.Equal(CommandError.MissingPosition, Assert.Single(result.Commands).Error);
        Assert.Equal(start.Random, result.Frame.Random);
        Assert.Equal(start.NextEntityId, result.Frame.NextEntityId);
    }

    [Fact]
    public void SpawnMovesDuringThisTickButEchoWaitsUntilNextTick()
    {
        using var match = Start();
        var first = match.Step(B(1, new SequencedCommand(1, Deploy(echo: true))));
        var marker = Inspect(first.Frame, 6);
        Assert.NotEqual(V(11, 20), marker.Spec.Position);
        Assert.Equal(new PendingEcho(T(2), Id(6)), Assert.Single(first.Frame.Pending));
        Assert.False(marker.Spec.Motion!.Value.EmitEcho);
        Assert.False(first.Frame.TryInspect(Id(7), out _));
        Assert.Empty(first.System);
        var second = match.Step(B(2));
        var receipt = Assert.Single(second.System);
        Assert.True(receipt.Succeeded);
        Assert.Equal(Id(7), receipt.Entity);
        var echo = Inspect(second.Frame, 7);
        Assert.Equal(marker.Spec.Position, echo.Spec.Position);
        Assert.Null(echo.Spec.Motion);
        Assert.Equal(Id(6), echo.Spec.Attribution!.Value.Source);
        Assert.NotEqual(marker.Spec.Position, Inspect(second.Frame, 6).Spec.Position);
        Assert.Empty(second.Frame.Pending);
        Assert.Empty(match.Step(B(3)).System);
    }

    [Fact]
    public void EarlierExternalRemovalRevalidatesDueInternalIntent()
    {
        using var match = Start();
        var first = match.Step(B(1, new SequencedCommand(1, Deploy(echo: true))));
        var second = match.Step(B(2,
            new(1, new RemoveMarkerCommand(Id(4), Id(6))),
            new(2, new RemoveMarkerCommand(Id(1), Id(6))),
            new(3, new RemoveMarkerCommand(Id(1), Id(6)))));
        Assert.Equal(new[] { CommandError.Unauthorized, CommandError.None, CommandError.MissingSource },
            second.Commands.Select(c => c.Error));
        Assert.False(second.Frame.TryInspect(Id(6), out _));
        Assert.Equal(CommandError.MissingSource, Assert.Single(second.System).Error);
        Assert.Equal(first.Frame.NextEntityId, second.Frame.NextEntityId);
        Assert.Equal(first.Frame.Random, second.Frame.Random);
        Assert.Empty(second.Frame.Pending);
    }

    [Fact]
    public void MovementAndPendingOrderIndependentOfArchInsertionOrder()
    {
        var rows = Initial().Concat(new[]
        {
            new EntityState(Id(9), new(EntityKind.Marker, Ownership: Ownership.Explicit(Id(4)),
                Position: V(0, 0), Motion: new MotionState(V(2, -2), EmitEcho: true))),
            new EntityState(Id(7), new(EntityKind.Marker, Ownership: Ownership.Explicit(Id(1)),
                Position: V(1, 1), Motion: new MotionState(V(-1, 3), EmitEcho: true))),
        }).ToArray();
        using var a = SimulationMatch.Start(42, rows, 10);
        using var b = SimulationMatch.Start(42, rows.Reverse(), 10);
        Assert.Equal(a.CurrentFrame.StateHash, b.CurrentFrame.StateHash);
        var x = a.Step(B(1)); var y = b.Step(B(1));
        Assert.Equal(new[] { new PendingEcho(T(2), Id(7)), new PendingEcho(T(2), Id(9)) }, x.Frame.Pending);
        Assert.Equal(x.Frame.StateHash, y.Frame.StateHash);
        x = a.Step(B(2)); y = b.Step(B(2));
        Assert.Equal(new[] { Id(10), Id(11) }, x.System.Select(i => i.Entity));
        Assert.Equal(x.System, y.System);
        Assert.Equal(x.Frame.StateHash, y.Frame.StateHash);
        Assert.Empty(CanonicalState.Diff(x.Frame, y.Frame));
    }

    [Fact]
    public void BootstrapBatchAndPublishedFramesDoNotExposeMutableState()
    {
        var rows = Initial();
        using var match = SimulationMatch.Start(42, rows, 6);
        rows[0] = default;
        var initial = match.CurrentFrame;
        Assert.Equal(EntityKind.Player, Inspect(initial, 1).Spec.Kind);
        var input = new[] { new SequencedCommand(1, Deploy(echo: true)) };
        var sealedBatch = new CommandBatch(T(1), input);
        input[0] = default;
        Assert.Throws<NotSupportedException>(() => ((IList<SequencedCommand>)sealedBatch.Commands)[0] = default);
        var first = match.Step(sealedBatch);
        Assert.True(Assert.Single(first.Commands).Succeeded);
        Assert.Throws<NotSupportedException>(() => ((IList<EntityState>)first.Frame.Entities)[0] = default);
        Assert.Throws<NotSupportedException>(() => ((IList<PendingEcho>)first.Frame.Pending)[0] = default);
        Assert.Throws<NotSupportedException>(() => ((IList<CommandReceipt>)first.Commands)[0] = default);
        var marker = Inspect(first.Frame, 6);
        var beforeHash = first.Frame.StateHash;
        _ = match.Step(B(2));
        Assert.Equal(5, initial.Entities.Count);
        Assert.Equal(marker, Inspect(first.Frame, 6));
        Assert.Equal(beforeHash, CanonicalState.Hash(first.Frame));
        Assert.False(initial.TryInspect(Id(6), out _));
        match.Dispose();
        Assert.Equal(beforeHash, first.Frame.StateHash);
        Assert.Throws<ObjectDisposedException>(() => match.Step(B(3)));
    }

    [Fact]
    public void PollingInspectionAndHashDoNotInfluenceSimulation()
    {
        using var a = Start();
        using var b = Start();
        for (ulong tick = 1; tick <= 20; tick++)
        {
            for (int i = 0; i < 10; i++)
            {
                _ = a.CurrentFrame.TryInspect(Id(3), out _);
                _ = CanonicalState.Dump(a.CurrentFrame);
                Assert.Equal(a.CurrentFrame.StateHash, CanonicalState.Hash(a.CurrentFrame));
            }
            var input = tick == 1 ? B(tick, new SequencedCommand(1, Deploy(true))) : B(tick);
            Assert.Equal(a.Step(input).Frame.StateHash, b.Step(input).Frame.StateHash);
        }
    }

    [Fact]
    public void UnexpectedSystemOverflowFaultsMatchAndNeverPublishesPartialState()
    {
        var rows = Initial().Append(new EntityState(Id(6), new(Position: new Vec2(Fixed6.MaxValue, Fixed6.Zero),
            Motion: new MotionState(V(30, 0))))).ToArray();
        using var match = SimulationMatch.Start(42, rows, 7);
        var before = match.CurrentFrame;
        Assert.Throws<OverflowException>(() => match.Step(B(1, new SequencedCommand(1, Deploy()))));
        Assert.True(match.IsFaulted);
        Assert.Same(before, match.CurrentFrame);
        Assert.Equal(Tick.Zero, before.Tick);
        Assert.False(before.TryInspect(Id(7), out _));
        Assert.Throws<InvalidOperationException>(() => match.Step(B(1)));
    }

    [Fact]
    public void HashIncludesRelevantFieldsAndDiffShowsPrecisePaths()
    {
        var rows = Initial().Append(new EntityState(Id(6), new(EntityKind.Marker,
            Parent: Id(3), Ownership: Ownership.Inherited, Target: Id(5),
            Attribution: new SourceSnapshot(Id(3), Id(1), Id(2)),
            Position: Vec2.Zero, Motion: new MotionState(V(1, -2), 1, -2, true)))).ToArray();
        using var baseline = SimulationMatch.Start(42, rows, 7);
        var original = baseline.CurrentFrame;
        var marker = rows[5].Spec;
        var cases = new (EntitySpec Spec, string Path)[]
        {
            (marker with { Position = new Vec2(new Fixed6(1), Fixed6.Zero) }, "entities[6].sd2.position.x.raw"),
            (marker with { Motion = marker.Motion!.Value with { RemainderY = -3 } }, "entities[6].sd2.motion.remainderY"),
            (marker with { Motion = marker.Motion!.Value with { VelocityPerSecond = V(2, -2) } }, "entities[6].sd2.motion.velocity.x.raw"),
            (marker with { Motion = marker.Motion!.Value with { EmitEcho = false } }, "entities[6].sd2.motion.emitEcho"),
            (marker with { Parent = Id(5) }, "entities[6].sd2.parent.parent"),
            (marker with { Ownership = Ownership.Explicit(Id(4)) }, "entities[6].sd2.ownership.owner"),
            (marker with { Target = Id(3) }, "entities[6].sd2.target.target"),
            (marker with { Attribution = new SourceSnapshot(Id(5), Id(4), Id(2)) }, "entities[6].sd2.attribution.source"),
            (marker with { Motion = null }, "entities[6].sd2.motion.type")
        };
        foreach (var (spec, path) in cases)
        {
            var copy = rows.ToArray();
            copy[5] = copy[5] with { Spec = spec };
            using var changed = SimulationMatch.Start(42, copy, 7);
            Assert.NotEqual(original.StateHash, changed.CurrentFrame.StateHash);
            Assert.Contains(CanonicalState.Diff(original, changed.CurrentFrame), d => d.Path == path);
        }
        using var seed = SimulationMatch.Start(43, rows, 7);
        using var allocator = SimulationMatch.Start(42, rows, 8);
        using var rate = SimulationMatch.Start(42, rows, 7, 31);
        Assert.Contains(CanonicalState.Diff(original, seed.CurrentFrame), d => d.Path == "rng[1].state");
        Assert.Contains(CanonicalState.Diff(original, allocator.CurrentFrame), d => d.Path == "nextEntityId");
        Assert.Contains(CanonicalState.Diff(original, rate.CurrentFrame), d => d.Path == "ticksPerSecond");
        var paths = CanonicalState.Dump(original).Select(f => f.Path).ToArray();
        Assert.Equal(paths.Length, paths.Distinct().Count());
    }

    [Fact]
    public void HashPendingAndRngAreAuthoritativeAndPresentationIsNot()
    {
        using var a = Start();
        using var b = Start();
        using var c = Start();
        var x = a.Step(B(1, new SequencedCommand(1, Deploy(true)))).Frame;
        var y = b.Step(B(1, new SequencedCommand(1, Deploy(false)))).Frame;
        Assert.Equal(x.Entities, y.Entities);
        Assert.Equal(x.Random, y.Random);
        Assert.NotEqual(x.StateHash, y.StateHash); // only future intent differs
        Assert.Contains(CanonicalState.Diff(x, y), d => d.Path == "pending.count");
        var z = c.Step(B(1)).Frame;
        Assert.NotEqual(x.Random, z.Random);
        Assert.Contains(CanonicalState.Diff(x, z), d => d.Path == "rng[1].state");
        // Reading a hypothetical preview/selection is not a simulation input.
        var rendererSelection = x.Entities.Reverse().Select(e => e.Id).ToArray();
        rendererSelection[0] = EntityId.None;
        Assert.Equal(x.StateHash, CanonicalState.Hash(x));
    }

    [Fact]
    public void CanonicalGoldenFixtureMatchesIndependentPythonOracle()
    {
        using var match = Start();
        Assert.Equal("94b4e2a8a53c2f3d15f61ef23f76154494f97eaaeaff0fd59d9ffc80f305be8d", match.CurrentFrame.StateHash);
        var first = match.Step(B(1, new(1, new DeployMarkerCommand(Id(4), Id(3), Vec2.Zero)),
            new(2, Deploy(true)), new(3, Deploy(true)), new(4, new DeployMarkerCommand(Id(4), Id(5), Vec2.Zero))));
        Assert.Equal("a9c3765e74b9984174a654fbdd40b2e386c3db7deb2e32c68f9ec36d282ee7e4", first.Frame.StateHash);
        Assert.Equal("ff7c9eea454491181d9d597af52e3ba0ae374f1eb56f3731b16b854ed3ab0ff2", match.Step(B(2)).Frame.StateHash);
        for (ulong tick = 3; tick <= 600; tick++)
        {
            var frame = match.Step(B(tick)).Frame;
            if (tick == 30)
                Assert.Equal("cf3286f230b66e2ccb1e69101737f759e0f8956db8f6e423bcf1d6fddaa3a6ac", frame.StateHash);
        }
        Assert.Equal("f48fb4c2bc7a32e0a6f565016e77af5d874b214e1ad4bbfd76ae742af2c8d423", match.CurrentFrame.StateHash);
    }

    [Fact]
    public void MotionComponentsRequirePositionAndCanBeRemoved()
    {
        using var w = SimulationWorld.Create();
        var ex = Assert.Throws<WorldRuleException>(() => w.Spawn(new(Motion: new MotionState(V(1, 1)))));
        Assert.Equal(WorldError.InvalidMotion, ex.Error);
        var generic = w.Spawn(new(Position: Vec2.Zero));
        Assert.Equal(WorldError.InvalidMotion,
            Assert.Throws<WorldRuleException>(() => w.SetMotion(generic, new MotionState(V(1, 1), EmitEcho: true))).Error);
        w.SetMotion(generic, new MotionState(V(1, 1)));
        Assert.Equal(WorldError.InvalidMotion, Assert.Throws<WorldRuleException>(() => w.SetPosition(generic, null)).Error);
        w.SetMotion(generic, null);
        w.SetPosition(generic, null);
        w.ValidateInvariants();
    }

    [Fact]
    public void SimCliRepeatableInvariantCultureAndAlternateSeed()
    {
        static (int Exit, string Output, string Error) Run(params string[] args)
        {
            using var output = new StringWriter(); using var error = new StringWriter();
            return (SD2.Headless.Program.Run(args, output, error), output.ToString(), error.ToString());
        }
        var a = Run("--sim");
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(a, Run("--sim"));
        }
        finally { CultureInfo.CurrentCulture = old; }
        Assert.Equal(0, a.Exit);
        Assert.Empty(a.Error);
        Assert.Contains("marker_6_after_tick_600=31.00044,-0.00002", a.Output);
        Assert.EndsWith("SD2_SIM_PASS" + Environment.NewLine, a.Output);
        var b = Run("--sim", "--seed", "99");
        Assert.Equal(0, b.Exit);
        Assert.NotEqual(a.Output, b.Output);
        Assert.Equal(b, Run("--sim", "--seed", "99"));
        Assert.Equal(2, Run("--sim", "--seed", "-1").Exit);
        Assert.Equal(2, Run("--sim", "--seed", "18446744073709551616").Exit);
    }
}
