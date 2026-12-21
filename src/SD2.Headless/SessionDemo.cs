// SPDX-License-Identifier: Apache-2.0
using System.Security.Cryptography;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Headless;

internal static class SessionDemo
{
    private static DefinitionId D(string id) => DefinitionId.Parse(id);
    private static EntityId E(ulong id) => new(id);
    private static ParticipantId P(ulong id) => new(id);
    private static void Check(bool test, string detail)
    {
        if (!test) throw new InvalidOperationException(detail);
    }

    internal static void Run(TextWriter output)
    {
        using var stream = typeof(SessionDemo).Assembly.GetManifestResourceStream("SD2.Headless.SessionPatch")
            ?? throw new InvalidOperationException("Missing session patch.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var rules = RulesLoader.LoadDefault(bytes.ToArray());
        var roots = new DefinitionSpawn[]
        {
            new(D("core:team")), new(D("core:team")),
            new(D("lab:controller"), Team:E(1)), new(D("lab:controller"), Team:E(1)),
            new(D("lab:controller"), Team:E(2)), new(D("core:player")),
            new(D("lab:owner_gate"), Owner:E(3)), new(D("lab:owner_gate"), Owner:E(3)),
            new(D("lab:team_gate"), Owner:E(3)), new(D("lab:enemy_gate"), Owner:E(3)),
            new(D("lab:any_gate")), new(D("core:fixture_unused"))
        };
        ParticipantBinding[] bindings = [new(P(101),E(3)),new(P(102),E(3)),new(P(103),E(4)),new(P(104),E(5)),new(P(105),E(6))];
        using var session = LocalSession.Start(42, rules, roots, bindings, P(101));
        using var direct = SimulationMatch.StartCommandMatch(42, rules, roots);
        using var chain = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Compare(SimulationFrame frame)
        {
            Check(frame.StateHash == direct.CurrentFrame.StateHash, "Direct canonical batch mismatch.");
            chain.AppendData(Convert.FromHexString(frame.StateHash));
        }
        var initial = session.CurrentFrame;
        Compare(initial);
        output.WriteLine("Supreme Defense 2 - Session & Commands (02.2)");
        output.WriteLine("rules_sha256=" + rules.RulesHash);
        output.WriteLine("participants=5 players=4 shared_player=3 participants:101,102");
        output.WriteLine("state_hash_0=" + initial.StateHash);
        string Wallet(ulong player, SimulationFrame frame)
        {
            var values = frame.Wallets.Single(x => x.Player == E(player)).Balances;
            Check(values.TryGet(D("core:gold"), out var gold) && values.TryGet(D("core:energy"), out _), "Missing wallet.");
            values.TryGet(D("core:energy"), out var energy);
            return $"gold:{gold},energy:{energy}";
        }
        output.WriteLine("shared_wallet_initial=" + Wallet(3, initial));
        SubmissionReceipt Submit(ulong participant, ulong sequence, ulong tick, ulong player, ulong source)
            => session.Submit(P(participant), new DeployRequest(sequence,new Tick(tick),E(player),E(source),Vec2.Zero));
        Check(Submit(999,1,1,3,7).Error == SessionError.UnknownParticipant, "Unknown participant accepted.");
        Check(Submit(101,1,1,4,7).Error == SessionError.PlayerMismatch, "Spoofed player accepted.");
        Check(Submit(101,1,2,3,7).Error == SessionError.WrongTick, "Future tick accepted.");
        Check(Submit(101,1,1,3,7).Accepted, "First request rejected.");
        Check(Submit(101,1,1,3,8).Error == SessionError.InvalidClientSequence, "Duplicate accepted.");
        Check(Submit(102,1,1,3,7).Accepted, "Shared player duplicate source admission failed.");
        Check(Submit(102,2,1,3,8).Accepted, "Shared player second action admission failed.");
        Check(Submit(103,1,1,4,7).Accepted, "Gameplay rejection must enter batch.");
        Check(Submit(103,2,1,4,9).Accepted, "Team request failed.");
        Check(Submit(104,1,1,5,10).Accepted, "Enemy request failed.");
        Check(Submit(105,1,1,6,11).Accepted, "Any-player request failed.");
        Check(Submit(101,2,1,3,12).Accepted, "Missing ability must enter batch.");
        output.WriteLine("session_rejections=UnknownParticipant,PlayerMismatch,WrongTick,InvalidClientSequence");
        Check(session.SetPaused(P(102),true) == SessionError.NotPauseAuthority, "Non-host paused.");
        Check(session.SetPaused(P(101),true) == SessionError.None, "Pause rejected.");
        Check(Submit(101,3,1,3,8).Error == SessionError.Paused, "Paused submission accepted.");
        Check(session.Advance().Error == SessionError.Paused && session.PendingCount == 8 &&
              ReferenceEquals(initial, session.CurrentFrame), "Pause did not freeze boundary.");
        output.WriteLine("pause=tick:0,pending:8,state_unchanged");
        Check(session.SetPaused(P(101),false) == SessionError.None, "Resume failed.");
        SessionAdvance Advance()
        {
            var a = session.Advance();
            Check(a.Committed, "Session tick failed.");
            var b = direct.Step(a.Batch);
            Check(b.Committed && b.Commands.SequenceEqual(a.Result!.Commands), "Canonical receipt mismatch.");
            Compare(a.Result!.Frame);
            return a;
        }
        var first = Advance();
        CommandError[] expected = [CommandError.None,CommandError.SourceAlreadyUsed,CommandError.None,
            CommandError.Unauthorized,CommandError.None,CommandError.None,CommandError.None,CommandError.MissingAbility];
        Check(first.Result!.Commands.Select(x => x.Error).SequenceEqual(expected), "Unexpected gameplay receipts.");
        output.WriteLine("tick_1_receipts=" + string.Join(",", first.Result.Commands.Select(c => c.Sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+c.Error)));
        var s1 = first.Result.Frame;
        Check(s1.NextEntityId == 23 && s1.TryInspect(E(14), out var child) && child.Spec.Parent == E(13) &&
            child.Spec.Ownership == Ownership.Inherited, "Spawned subtree wrong.");
        output.WriteLine("shared_wallet_after_tick_1=" + Wallet(3, s1));
        output.WriteLine("team_wallet_after_tick_1=" + Wallet(4,s1));
        output.WriteLine("enemy_wallet_after_tick_1=" + Wallet(5,s1));
        output.WriteLine("spawned_roots=13,15,17,19,21 children=5");
        output.WriteLine("state_hash_1=" + s1.StateHash);
        Check(Submit(101,3,2,3,8).Accepted, "Retry after pause failed.");
        var second = Advance();
        Check(second.Result!.Commands.Single().Error == CommandError.InsufficientResources, "Cost should reject.");
        var s2 = second.Result.Frame;
        Check(s2.NextEntityId == s1.NextEntityId && s2.Random == s1.Random &&
            Wallet(3,s2) == Wallet(3,s1), "Partial cost/ID/RNG mutation.");
        output.WriteLine("tick_2_receipt=InsufficientResources");
        output.WriteLine("rejected_cost_wallet=" + Wallet(3,s2) + " next_id=" + s2.NextEntityId.ToString(System.Globalization.CultureInfo.InvariantCulture) + " rng_unchanged");
        output.WriteLine("state_hash_2=" + s2.StateHash);
        for (int i = 3; i <= 600; i++) Advance();
        output.WriteLine("canonical_batch_hashes=601/601");
        output.WriteLine("state_hash_600=" + session.CurrentFrame.StateHash);
        output.WriteLine("chain_sha256=" + Convert.ToHexStringLower(chain.GetHashAndReset()));
        output.WriteLine("SD2_SESSION_PASS");
    }
}
