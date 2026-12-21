// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Tests;

public sealed class SessionTests
{
    private static EntityId E(ulong id) => new(id);
    private static ParticipantId P(ulong id) => new(id);
    private static DefinitionId D(string id) => DefinitionId.Parse(id);
    private static byte[] Bytes(string value) => Encoding.UTF8.GetBytes(value);
    private static Vec2 V(string x, string y = "0") => new(Fixed6.Parse(x), Fixed6.Parse(y));
    private static JsonObject Patch()
    {
        JsonObject entities = new();
        JsonObject Player(string gold, string energy) => new()
        {
            ["components"] = new JsonObject
            {
                ["core:kind"] = new JsonObject { ["value"] = "player" },
                ["core:wallet"] = new JsonObject { ["balances"] = new JsonObject { ["core:gold"] = gold, ["core:energy"] = energy } }
            },
            ["children"] = new JsonArray()
        };
        entities["lab:player"] = Player("150","7");
        entities["lab:poor"] = Player("10","7");
        foreach (var (name, permission) in new[] { ("own","owner"), ("team","team"), ("enemy","enemy"), ("any","anyPlayer") })
        {
            entities["lab:"+name] = new JsonObject
            {
                ["components"] = new JsonObject
                {
                    ["core:kind"] = new JsonObject { ["value"] = "tower" },
                    ["core:position"] = new JsonObject { ["x"] = "10", ["y"] = "20" },
                    ["core:deploy"] = new JsonObject
                    {
                        ["definition"] = "core:fixture_tower", ["permission"] = permission,
                        ["costs"] = new JsonObject { ["core:gold"] = "40", ["core:energy"] = "3" }
                    }
                },
                ["children"] = new JsonArray()
            };
        }
        return new JsonObject { ["entities"] = entities };
    }

    private static RulesPackage Rules(JsonObject? patch = null) => RulesLoader.LoadDefault(Bytes((patch ?? Patch()).ToJsonString()));
    private static JsonObject Components(JsonObject patch, string id) => (JsonObject)patch["entities"]![id]!["components"]!;
    private static DefinitionSpawn[] Roots() =>
    [
        new(D("core:team")), new(D("core:team")),
        new(D("lab:player"),Team:E(1)), new(D("lab:player"),Team:E(1)),
        new(D("lab:player"),Team:E(2)), new(D("lab:poor")), new(D("core:player")),
        new(D("lab:own"),Owner:E(3)), new(D("lab:own"),Owner:E(3)),
        new(D("lab:team"),Owner:E(3)), new(D("lab:enemy"),Owner:E(3)), new(D("lab:any")),
        new(D("lab:enemy")), new(D("core:fixture_unused"))
    ];
    private static ParticipantBinding[] Bindings() =>
    [new(P(101),E(3)),new(P(102),E(3)),new(P(103),E(4)),new(P(104),E(5)),new(P(105),E(6)),new(P(106),E(7))];
    private static LocalSession Start(RulesPackage? rules = null) => LocalSession.Start(42,rules??Rules(),Roots(),Bindings(),P(101));
    private static DeployRequest Request(ulong seq=1, ulong tick=1, ulong actor=3, ulong source=8, Vec2 offset=default)
        => new(seq,new Tick(tick),E(actor),E(source),offset);
    private static ResourceAmounts Balances(SimulationFrame f, ulong actor=3) => f.Wallets.Single(x => x.Player == E(actor)).Balances;
    private static Fixed6 Balance(SimulationFrame f,string resource,ulong actor=3)
    {
        Assert.True(Balances(f,actor).TryGet(D(resource),out var value));
        return value;
    }
    private static CommandBatch B(ulong tick, params SimulationCommand[] commands) =>
        new(new Tick(tick), commands.Select((c,i) => new SequencedCommand((uint)i+1,c)));
    private static DeployDefinitionCommand C(ulong actor, ulong source, Vec2 offset=default) => new(E(actor),E(source),offset);

    [Fact]
    public void ParticipantMappingIsCopiedAndSharedPlayerIsOneAuthoritativeWallet()
    {
        var mapping = Bindings();
        using var session = LocalSession.Start(42,Rules(),Roots(),mapping,P(101));
        mapping[0] = new(P(999),E(5));
        Assert.Equal(P(101),session.Bindings[0].Participant);
        var first = session.Submit(P(101),Request());
        var second = session.Submit(P(102),Request(source:9));
        Assert.True(first.Accepted);
        Assert.True(second.Accepted);
        Assert.Equal((uint)1,first.Sequence);
        Assert.Equal((uint)2,second.Sequence);
        var result = session.Advance();
        Assert.True(result.Committed);
        Assert.All(result.Result!.Commands,c=>Assert.True(c.Succeeded));
        Assert.Equal(Fixed6.Parse("70"),Balance(session.CurrentFrame,"core:gold"));
        Assert.Equal(Fixed6.Parse("1"),Balance(session.CurrentFrame,"core:energy"));
        Assert.Equal(Fixed6.Parse("150"),Balance(session.CurrentFrame,"core:gold",4));
        Assert.Equal(E(3),result.Batch!.Commands[1].Command!.ActingPlayer);
    }

    [Fact]
    public void SessionAdmissionRejectionsDoNotConsumeSequenceOrTickAndAcceptedDoes()
    {
        using var session = Start();
        var s0 = session.CurrentFrame;
        Assert.Equal(SessionError.UnknownParticipant,session.Submit(P(999),Request()).Error);
        Assert.Equal(SessionError.PlayerMismatch,session.Submit(P(101),Request(actor:4)).Error);
        Assert.Equal(SessionError.InvalidClientSequence,session.Submit(P(101),Request(seq:0)).Error);
        Assert.Equal(SessionError.WrongTick,session.Submit(P(101),Request(tick:0)).Error);
        Assert.Equal(SessionError.WrongTick,session.Submit(P(101),Request(tick:2)).Error);
        Assert.Equal(SessionError.UnsupportedRequest,session.Submit(P(101),null).Error);
        Assert.Equal(0,session.PendingCount);
        Assert.Same(s0,session.CurrentFrame);
        Assert.True(session.Submit(P(101),Request(source:999)).Accepted);
        Assert.Equal(SessionError.InvalidClientSequence,session.Submit(P(101),Request()).Error);
        Assert.Equal(CommandError.MissingSource,session.Advance().Result!.Commands.Single().Error);
        Assert.Equal(SessionError.InvalidClientSequence,session.Submit(P(101),Request(tick:2)).Error);
        Assert.True(session.Submit(P(101),Request(seq:2,tick:2)).Accepted);
    }

    [Fact]
    public void PauseIsGlobalBoundaryAndDoesNotLoseQueuedInputs()
    {
        using var session=Start();
        Assert.True(session.Submit(P(101),Request()).Accepted);
        var old=session.CurrentFrame;
        Assert.Equal(SessionError.NotPauseAuthority,session.SetPaused(P(102),true));
        Assert.Equal(SessionError.UnknownParticipant,session.SetPaused(P(0),true));
        Assert.Equal(SessionError.None,session.SetPaused(P(101),true));
        Assert.Equal(SessionError.Paused,session.Advance().Error);
        Assert.Equal(SessionError.Paused,session.Submit(P(102),Request()).Error);
        Assert.Equal(1,session.PendingCount);
        Assert.Same(old,session.CurrentFrame);
        Assert.Equal(SessionError.None,session.SetPaused(P(101),false));
        Assert.True(session.Submit(P(102),Request(source:9)).Accepted);
        Assert.True(session.Advance().Committed);
        Assert.Equal(new Tick(1),session.CurrentFrame.Tick);
        Assert.Equal(0,session.PendingCount);
    }

    [Fact]
    public void QueueLimitIsBoundedAndRejectedSequenceCanBeRetriedNextTick()
    {
        using var session=Start();
        for (ulong i=1;i<=LocalSession.MaxCommandsPerTick;i++)
            Assert.True(session.Submit(P(101),Request(seq:i,source:999)).Accepted);
        ulong next=(ulong)LocalSession.MaxCommandsPerTick+1;
        Assert.Equal(SessionError.QueueFull,session.Submit(P(101),Request(seq:next)).Error);
        var result=session.Advance();
        Assert.Equal(LocalSession.MaxCommandsPerTick,result.Result!.Commands.Count);
        Assert.True(session.Submit(P(101),Request(seq:next,tick:2)).Accepted);
    }

    [Fact]
    public void BadBindingsAndDisposalAreRejected()
    {
        var rules=Rules();
        foreach (ParticipantBinding[] bindings in new ParticipantBinding[][] {
            [], [new(P(0),E(3))], [new(P(101),E(1))], [new(P(101),E(900))],
            [new(P(101),E(3)),new(P(101),E(4))], [new(P(102),E(3))],
            Enumerable.Range(1,65).Select(i=>new ParticipantBinding(P((ulong)i),E(3))).ToArray()
        })
            Assert.Throws<ArgumentException>(()=>LocalSession.Start(42,rules,Roots(),bindings,P(101)));
        using var session=Start();
        var old=session.CurrentFrame;
        session.Dispose();
        session.Dispose();
        Assert.Same(old,session.CurrentFrame);
        Assert.Throws<ObjectDisposedException>(()=>session.Submit(P(101),Request()));
        Assert.Throws<ObjectDisposedException>(()=>session.Advance());
        Assert.Throws<ObjectDisposedException>(()=>session.SetPaused(P(101),true));
    }

    [Theory]
    [InlineData(3,8,CommandError.None)] // own
    [InlineData(4,8,CommandError.Unauthorized)] // ally not owner
    [InlineData(5,8,CommandError.Unauthorized)]
    [InlineData(3,10,CommandError.None)] // own permitted by team
    [InlineData(4,10,CommandError.None)]
    [InlineData(5,10,CommandError.Unauthorized)]
    [InlineData(3,11,CommandError.Unauthorized)]
    [InlineData(4,11,CommandError.Unauthorized)]
    [InlineData(5,11,CommandError.None)]
    [InlineData(6,11,CommandError.InsufficientResources)] // no team, enemy, but gold insufficient
    [InlineData(3,12,CommandError.None)] // neutral any
    [InlineData(3,13,CommandError.Unauthorized)] // neutral: no enemy
    [InlineData(7,12,CommandError.MissingResourceAccount)]
    [InlineData(3,14,CommandError.MissingAbility)]
    [InlineData(3,99,CommandError.MissingSource)]
    [InlineData(1,8,CommandError.InvalidActor)]
    [InlineData(99,8,CommandError.InvalidActor)]
    public void PermissionAndCostAreIndependentOfParticipantAdmission(int actor,int source,CommandError expected)
    {
        using var match=SimulationMatch.StartCommandMatch(42,Rules(),Roots());
        var initial=match.CurrentFrame;
        var result=match.Step(B(1,C((ulong)actor,(ulong)source)));
        Assert.True(result.Committed);
        Assert.Equal(expected,result.Commands.Single().Error);
        if(expected!=CommandError.None)
        {
            Assert.Equal(initial.NextEntityId,result.Frame.NextEntityId);
            Assert.Equal(initial.Random,result.Frame.Random);
            Assert.Equal(initial.Wallets.ToArray(),result.Frame.Wallets.ToArray());
            Assert.Equal(initial.Entities.ToArray(),result.Frame.Entities.ToArray());
        }
    }

    [Fact]
    public void ConflictAndCostFailureAreRevalidatedInCanonicalOrderWithoutPartialEffects()
    {
        using var match=SimulationMatch.StartCommandMatch(42,Rules(),Roots());
        var s0=match.CurrentFrame;
        var first=match.Step(B(1,C(3,8),C(3,8),C(3,9),C(4,10)));
        Assert.Equal(new[]{CommandError.None,CommandError.SourceAlreadyUsed,CommandError.None,CommandError.None},
            first.Commands.Select(c=>c.Error));
        Assert.Equal(s0.NextEntityId+6,first.Frame.NextEntityId);
        Assert.Equal(s0.Random,first.Frame.Random);
        Assert.Equal(Fixed6.Parse("150"),Balance(s0,"core:gold"));
        Assert.Equal(Fixed6.Parse("70"),Balance(first.Frame,"core:gold"));
        Assert.Equal(Fixed6.Parse("1"),Balance(first.Frame,"core:energy"));
        var root=first.Commands[0].Entity;
        Assert.True(first.Frame.TryInspect(root,out var spawned));
        Assert.Equal(D("core:fixture_tower"),spawned.Spec.Definition);
        Assert.Equal(E(3),spawned.Spec.Ownership.Owner);
        Assert.True(first.Frame.TryInspect(new(root.Value+1),out var child));
        Assert.Equal(Ownership.Inherited,child.Spec.Ownership);
        Assert.Equal(root,child.Spec.Parent);
        var second=match.Step(B(2,C(3,8)));
        Assert.Equal(CommandError.InsufficientResources,second.Commands.Single().Error);
        Assert.Equal(first.Frame.NextEntityId,second.Frame.NextEntityId);
        Assert.Equal(first.Frame.Wallets.ToArray(),second.Frame.Wallets.ToArray());
        Assert.Equal(first.Frame.Entities.ToArray(),second.Frame.Entities.ToArray());
        Assert.Equal(first.Frame.Random,second.Frame.Random);
    }

    [Fact]
    public void MissingSecondAccountOrGoldAndPositionOverflowDoNotConsumeFirstCostOrIds()
    {
        var patch=Patch();
        ((JsonObject)Components(patch,"lab:player")["core:wallet"]!["balances"]!).Remove("core:gold");
        using var missing=SimulationMatch.StartCommandMatch(42,Rules(patch),Roots());
        var s0=missing.CurrentFrame;
        Assert.Equal(CommandError.MissingResourceAccount,missing.Step(B(1,C(3,8))).Commands.Single().Error);
        Assert.Equal(s0.Wallets.ToArray(),missing.CurrentFrame.Wallets.ToArray());
        using var match=SimulationMatch.StartCommandMatch(42,Rules(),Roots());
        var before=match.CurrentFrame;
        var result=match.Step(B(1,C(3,8,new Vec2(new Fixed6(long.MaxValue),Fixed6.Zero)),C(6,12),C(3,8)));
        Assert.Equal(new[]{CommandError.PositionOverflow,CommandError.InsufficientResources,CommandError.None},result.Commands.Select(x=>x.Error));
        Assert.Equal(before.NextEntityId+2,result.Frame.NextEntityId);
        Assert.Equal(Fixed6.Parse("7"),Balance(result.Frame,"core:energy",6));
        Assert.Equal(Fixed6.Parse("10"),Balance(result.Frame,"core:gold",6));
        Assert.Equal(Fixed6.Parse("110"),Balance(result.Frame,"core:gold"));
    }

    [Fact]
    public void FirstMovementOverflowRejectsWholeSpawnIncludingChildrenAndCost()
    {
        var patch=Patch();
        Components(patch,"lab:own")["core:deploy"]!["definition"]="core:fixture_agent";
        using var match=SimulationMatch.StartCommandMatch(42,Rules(patch),Roots());
        var s0=match.CurrentFrame;
        var offset=new Vec2(new Fixed6(long.MaxValue-10_000_000),Fixed6.Zero);
        var result=match.Step(B(1,C(3,8,offset)));
        Assert.Equal(CommandError.PositionOverflow,result.Commands.Single().Error);
        Assert.Equal(s0.NextEntityId,result.Frame.NextEntityId);
        Assert.Equal(s0.Wallets.ToArray(),result.Frame.Wallets.ToArray());
    }

    [Fact]
    public void PlayerCanBeAnActionSourceAndAnExactMultiResourcePaymentCanReachZero()
    {
        var patch=Patch();
        var player=Components(patch,"lab:player");
        player["core:position"]=new JsonObject {["x"]="0",["y"]="0"};
        player["core:deploy"]=Components(patch,"lab:own")["core:deploy"]!.DeepClone();
        player["core:wallet"]!["balances"]!["core:gold"]="40";
        player["core:wallet"]!["balances"]!["core:energy"]="3";
        using var match=SimulationMatch.StartCommandMatch(42,Rules(patch),Roots());
        var result=match.Step(B(1,C(4,3),C(3,3),C(3,8)));
        Assert.Equal(new[]{CommandError.Unauthorized,CommandError.None,CommandError.InsufficientResources},result.Commands.Select(x=>x.Error));
        Assert.Equal(Fixed6.Zero,Balance(result.Frame,"core:gold"));
        Assert.Equal(Fixed6.Zero,Balance(result.Frame,"core:energy"));
    }

    [Fact]
    public void FreeAnyPlayerActionDoesNotRequireWalletAndDifferentPlayerUsesOwnCost()
    {
        var patch=Patch();
        Components(patch,"lab:any")["core:deploy"]!["costs"]=new JsonObject();
        using var match=SimulationMatch.StartCommandMatch(42,Rules(patch),Roots());
        var s0=match.CurrentFrame;
        var result=match.Step(B(1,C(7,12),C(5,11)));
        Assert.All(result.Commands,x=>Assert.True(x.Succeeded));
        Assert.Equal(s0.NextEntityId+4,result.Frame.NextEntityId);
        Assert.Equal(Fixed6.Parse("150"),Balance(result.Frame,"core:gold",3));
        Assert.Equal(Fixed6.Parse("110"),Balance(result.Frame,"core:gold",5));
        Assert.DoesNotContain(result.Frame.Wallets,w=>w.Player==E(7));
    }

    [Fact]
    public void EightParticipantsCanShareOnePlayerWithIndependentHighWatermarks()
    {
        var bindings=Enumerable.Range(1,8).Select(i=>new ParticipantBinding(P((ulong)i),E(3))).ToArray();
        using var session=LocalSession.Start(42,Rules(),Roots(),bindings,P(1));
        foreach(var binding in bindings) Assert.True(session.Submit(binding.Participant,Request()).Accepted);
        var result=session.Advance();
        Assert.Equal(8,result.Result!.Commands.Count);
        Assert.Single(result.Result.Commands,c=>c.Succeeded);
        Assert.Equal(7,result.Result.Commands.Count(c=>c.Error==CommandError.SourceAlreadyUsed));
        Assert.Equal(Fixed6.Parse("110"),Balance(result.Result.Frame,"core:gold"));
    }

    [Fact]
    public void WrongBatchShapeRejectsWholeBeforeMutation()
    {
        using var match=SimulationMatch.StartCommandMatch(42,Rules(),Roots());
        var s0=match.CurrentFrame;
        Assert.Equal(BatchError.UnsupportedCommand,match.Step(B(1,C(3,8),new DeployMarkerCommand(E(3),E(8),Vec2.Zero))).Error);
        Assert.Equal(BatchError.InvalidSequence,match.Step(new(new Tick(1),[new(1,C(3,8)),new(1,C(3,9))])).Error);
        Assert.Equal(BatchError.WrongTick,match.Step(B(2,C(3,8))).Error);
        Assert.Same(s0,match.CurrentFrame);
    }

    [Fact]
    public void SessionAndDirectBatchMatchAcross600TicksEvenWithDifferentParticipantIds()
    {
        var rules=Rules();
        using var a=Start(rules);
        using var b=LocalSession.Start(42,rules,Roots(),Bindings().Select(x=>x with {Participant=P(x.Participant.Value+1000)}),P(1101));
        using var direct=SimulationMatch.StartCommandMatch(42,rules,Roots());
        Assert.Equal(a.CurrentFrame.StateHash,b.CurrentFrame.StateHash);
        Assert.Equal(a.CurrentFrame.StateHash,direct.CurrentFrame.StateHash);
        for(ulong t=1;t<=600;t++)
        {
            if(t<=3)
            {
                Assert.True(a.Submit(P(101),Request(seq:t,tick:t)).Accepted);
                Assert.True(b.Submit(P(1101),Request(seq:t,tick:t)).Accepted);
            }
            var x=a.Advance();var y=b.Advance();
            Assert.Equal(x.Batch!.Commands.ToArray(),y.Batch!.Commands.ToArray());
            var d=direct.Step(x.Batch);
            Assert.Equal(x.Result!.Commands.ToArray(),d.Commands.ToArray());
            Assert.Equal(x.Result.Frame.StateHash,y.Result!.Frame.StateHash);
            Assert.Equal(x.Result.Frame.StateHash,d.Frame.StateHash);
        }
    }

    [Theory]
    [InlineData("negative-wallet",RulesError.InvalidValue)]
    [InlineData("zero-cost",RulesError.InvalidValue)]
    [InlineData("negative-cost",RulesError.InvalidValue)]
    [InlineData("unknown-permission",RulesError.InvalidValue)]
    [InlineData("unknown-target",RulesError.UnknownDefinition)]
    [InlineData("player-target",RulesError.InvalidValue)]
    [InlineData("positionless-target",RulesError.InvalidValue)]
    [InlineData("wallet-non-player",RulesError.InvalidValue)]
    [InlineData("missing-position",RulesError.InvalidValue)]
    [InlineData("invalid-resource-id",RulesError.InvalidId)]
    [InlineData("invalid-amount",RulesError.InvalidValue)]
    [InlineData("too-many-accounts",RulesError.LimitExceeded)]
    public void InvalidWalletsAndDeployDefinitionsAreRejected(string variant,RulesError error)
    {
        var patch=Patch();var player=Components(patch,"lab:player");var own=Components(patch,"lab:own");
        var amounts=(JsonObject)player["core:wallet"]!["balances"]!;
        var action=own["core:deploy"]!;
        switch(variant)
        {
            case "negative-wallet": amounts["core:gold"]="-1";break;
            case "zero-cost": action["costs"]!["core:gold"]="0";break;
            case "negative-cost": action["costs"]!["core:gold"]="-1";break;
            case "unknown-permission": action["permission"]="all";break;
            case "unknown-target":action["definition"]="lab:missing";break;
            case "player-target":action["definition"]="lab:player";break;
            case "positionless-target":action["definition"]="core:fixture_weapon";break;
            case "wallet-non-player": own["core:wallet"]=player["core:wallet"]!.DeepClone();break;
            case "missing-position":own.Remove("core:position");break;
            case "invalid-resource-id":amounts["GOLD"]="1";break;
            case "invalid-amount":amounts["core:gold"]="9223372036854.775808";break;
            case "too-many-accounts": for(int i=0;i<65;i++) amounts["lab:r"+i.ToString(CultureInfo.InvariantCulture)]="0";break;
        }
        Assert.Equal(error,Assert.Throws<RulesValidationException>(()=>Rules(patch)).Code);
    }

    [Fact]
    public void NewRulesRoundtripAndWalletStateAreImmutableAndHashed()
    {
        var patch=Patch();
        var rules=Rules(patch);
        var roundtrip=RulesLoader.Load(Bytes(rules.ExportJson()));
        Assert.Equal(rules.RulesHash,roundtrip.RulesHash);
        Assert.Equal("7",rules.Get(D("lab:player")).InitialWallet!.Items[0].Amount.ToString());
        using var a=SimulationMatch.StartCommandMatch(42,rules,Roots());
        using var b=SimulationMatch.StartCommandMatch(42,roundtrip,Roots());
        var old=a.CurrentFrame;
        a.Step(B(1,C(3,8)));
        b.Step(CommandBatch.Empty(new Tick(1)));
        Assert.NotEqual(a.CurrentFrame.StateHash,b.CurrentFrame.StateHash);
        Assert.Equal(Fixed6.Parse("150"),Balance(old,"core:gold"));
        Assert.Contains(CanonicalState.Diff(a.CurrentFrame,b.CurrentFrame),
            x=>x.Path=="entities[3].sd2.wallet.accounts[1].amount.raw"&&x.Left=="110000000"&&x.Right=="150000000");
        Assert.Throws<NotSupportedException>(()=>((IList<ResourceAmount>)Balances(old).Items)[0]=default);
    }

    [Fact]
    public void DemoProducesSameOutputAcrossCulturesAndRepeatedInvocations()
    {
        var old=CultureInfo.CurrentCulture;
        string Run()
        {
            using var output=new StringWriter(CultureInfo.InvariantCulture);using var error=new StringWriter();
            Assert.Equal(0,Headless.Program.Run(["--session-demo"],output,error));
            Assert.Empty(error.ToString());
            return output.ToString();
        }
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");var a=Run();
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("en-US");Assert.Equal(a,Run());
            Assert.Contains("rules_sha256=93dda4be85f5aedd90b5b368d6574fd7beb98d968362687eb8b23b1875082571",a);
            Assert.Contains("state_hash_0=d589d201d42f7d7d055c11d4f15027ad11e5e4ea64015ab179a43ad832d55269",a);
            Assert.Contains("state_hash_1=e6b71b6f69491080f5557dea6c1a77c1d9769a9d3682227dfd5d317367a3ad44",a);
            Assert.Contains("state_hash_2=150dd0267808852ec3d5b4628cd298781868e70e188c9c1c91f3a3c029219124",a);
            Assert.Contains("state_hash_600=8f8fdd3d2f8e71ffa0e2cc938952ce399efe326d0f41c9a31cb3c619cca16cc2",a);
            Assert.Contains("chain_sha256=0a57a6402f1dde8d359a6b8e2af49c6b0e586c76f02cca815b70445e62a6056d",a);
            Assert.Contains("canonical_batch_hashes=601/601",a);
            Assert.EndsWith("SD2_SESSION_PASS"+Environment.NewLine,a);
        }
        finally{CultureInfo.CurrentCulture=old;}
    }
}
