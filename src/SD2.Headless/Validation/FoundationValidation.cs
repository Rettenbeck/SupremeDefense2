// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using SD2.Simulation;
using static SD2.Headless.Validation.FoundationScenario;

namespace SD2.Headless.Validation;

internal static class FoundationValidation
{
    // Generated independently by the Python oracle in experiments/results/PHASE-014.
    // These are semantic goldens, not fixtures recorded from production output.
    internal static string? Expected(int agents, ulong seed, int ticks) => (agents, seed, ticks) switch
    {
        (64, 42, 600) => "149b932646a6ab2319d2d5c89b185668212ac53067380ec03709d194fa2ec5ff",
        (64, 99, 600) => "0cf3a7fcd27a19bbb566e8d7841d4a8683726c363c5988cde700e84e348c561b",
        (1000, 42, 390) => "2381306a8dac6743d670851dc9876d658ae1fbe57456a7a4956d34ddbe4f6a0a",
        (10000, 42, 390) => "6bd4dbe4a34bbd23dae469a60dcd6d2586af0abf8c6b272d4e0087f6b5969590",
        _ => null
    };

    internal static void CheckDigest(string digest, int agents, ulong seed, int ticks)
    {
        if (Expected(agents, seed, ticks) is { } expected)
            Check(digest == expected, "independent hash-chain golden: expected " + expected + ", got " + digest);
    }

    internal static void Chain(ulong seed, bool reverse, TextWriter output)
    {
        using var match = Start(ChainAgents, seed, reverse);
        using var chain = new ChainDigest();
        output.WriteLine("Supreme Defense 2 - Hash chain (01.4)");
        output.WriteLine("seed=" + seed.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("agents=64; ticks=600; includes=S0");
        void Record(SimulationFrame frame)
        {
            chain.Add(frame);
            output.WriteLine(frame.Tick + "=" + frame.StateHash);
        }
        Record(match.CurrentFrame);
        for (int t = 1; t <= ChainTicks; t++)
        {
            var step = match.Step(Batch(ChainAgents, t));
            CheckStep(step, ChainAgents, t);
            Record(step.Frame);
        }
        CheckAgents(match.CurrentFrame, ChainAgents);
        var digest = chain.Finish();
        CheckDigest(digest, ChainAgents, seed, ChainTicks);
        output.WriteLine("chain_sha256=" + digest);
        output.WriteLine("SD2_CHAIN_PASS");
    }

    internal static void Verify(TextWriter output)
    {
        using var first = Start(ChainAgents, DefaultSeed, reverse: false);
        using var reverse = Start(ChainAgents, DefaultSeed, reverse: true);
        using var different = Start(ChainAgents, AlternateSeed, reverse: true);
        using var a = new ChainDigest();
        using var b = new ChainDigest();
        using var c = new ChainDigest();
        for (int t = 0; t <= ChainTicks; t++)
        {
            if (t != 0)
            {
                var batch = Batch(ChainAgents, t);
                CheckStep(first.Step(batch), ChainAgents, t);
                // Different world and observer frequency interleaved into the same process.
                CheckStep(different.Step(batch), ChainAgents, t);
                _ = reverse.CurrentFrame.TryInspect(new(8), out _);
                CheckStep(reverse.Step(batch), ChainAgents, t);
            }
            var left = first.CurrentFrame;
            var right = reverse.CurrentFrame;
            var other = different.CurrentFrame;
            if (left.StateHash != right.StateHash)
            {
                var diffs = CanonicalState.Diff(left, right);
                throw new InvalidOperationException("First mismatch at tick " + left.Tick + ": " +
                    string.Join("; ", diffs.Take(5).Select(d => d.Path + ": " + d.Left + " != " + d.Right)));
            }
            Check(left.StateHash != other.StateHash, "different seed must differ at every boundary");
            if (t == 1)
                Check(left.TryInspect(new(72), out var l) && other.TryInspect(new(72), out var r) &&
                      l.Spec.Motion != r.Spec.Motion, "different seed affects sample RNG-driven motion");
            a.Add(left); b.Add(right); c.Add(other);
        }
        CheckAgents(first.CurrentFrame, ChainAgents);
        CheckAgents(reverse.CurrentFrame, ChainAgents);
        CheckAgents(different.CurrentFrame, ChainAgents);
        string digest = a.Finish(), reverseDigest = b.Finish(), otherDigest = c.Finish();
        Check(digest == reverseDigest && digest != otherDigest, "chain repeatability");
        CheckDigest(digest, ChainAgents, DefaultSeed, ChainTicks);
        CheckDigest(otherDigest, ChainAgents, AlternateSeed, ChainTicks);

        // Fault injection is a different typed input, not a mutable ECS escape.
        // Match S0..S30, at tick 31 add exactly one raw position unit to the deploy.
        using var normal = Start(ChainAgents, DefaultSeed, reverse: false);
        using var changed = Start(ChainAgents, DefaultSeed, reverse: true);
        Check(normal.CurrentFrame.StateHash == changed.CurrentFrame.StateHash, "desync test S0");
        for (int t = 1; t <= 31; t++)
        {
            CheckStep(normal.Step(Batch(ChainAgents, t)), ChainAgents, t);
            CheckStep(changed.Step(Batch(ChainAgents, t, perturb: t == 31)), ChainAgents, t);
            Check((normal.CurrentFrame.StateHash == changed.CurrentFrame.StateHash) == (t < 31), "first divergent tick");
        }
        var diff = CanonicalState.Diff(normal.CurrentFrame, changed.CurrentFrame);
        Check(diff.Count == 1 && diff[0].Path == "entities[74].sd2.position.x.raw" &&
              long.Parse(diff[0].Right!, CultureInfo.InvariantCulture) - long.Parse(diff[0].Left!, CultureInfo.InvariantCulture) == 1,
              "same-tick exact field diff");
        output.WriteLine("Supreme Defense 2 - Foundation Validation (01.4)");
        output.WriteLine("hashes_compared=601");
        output.WriteLine("insertion_order=forward_vs_reverse,identical");
        output.WriteLine("seed_42_chain_sha256=" + digest);
        output.WriteLine("seed_99_chain_sha256=" + otherDigest);
        output.WriteLine("different_seed=all_boundaries_differ");
        output.WriteLine("independent_oracle=ok");
        output.WriteLine("first_divergent_tick=31");
        output.WriteLine("field_diff=" + diff[0].Path + ":" + diff[0].Left + "->" + diff[0].Right);
        output.WriteLine("SD2_VERIFY_PASS");
    }
}
