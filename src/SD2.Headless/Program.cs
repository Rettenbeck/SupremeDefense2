// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Random;
using SD2.Core.Time;
using SD2.Headless.Validation;

namespace SD2.Headless;

public static class Program
{
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    // Explicit streams make argument handling testable without replacing global Console state.
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args is ["--help"] or ["-h"])
        {
            output.WriteLine("Supreme Defense 2 - Client integration (03.1)");
            output.WriteLine("Usage: SD2.Headless [--demo [--seed <uint64>] | --ecs | --sim [--seed <uint64>] | --chain [--seed <uint64>] [--reverse] | --verify | --bench [--json] [--reverse] | --validate | --help | --version]");
            output.WriteLine("Rules: --rules-demo | --rules-check [--base file] [--patch file]... | --rules-export <new-file> [--base file] [--patch file]... | --rules-schema <new-file> | --rules-run <definition-id> [--base file] [--patch file]...");
            output.WriteLine("Session: --session-demo (local participants, ordered batches, permissions, costs, pause).");
            output.WriteLine("Snapshot: --snapshot-demo [<new-file>] | --snapshot-check <file> | --snapshot-extract-rules <file> <new-file> | --snapshot-resume <file> <empty-ticks:0..10000>");
            output.WriteLine("Replay: --replay-demo [<new-file>] | --replay-demo --from-save <new-file> | --replay-check <file> | --replay-chain <file> | --replay-extract-rules <file> <new-file>");
            output.WriteLine("Client: --client-chain (canonical reference, ticks 0..600).");
            output.WriteLine("Deterministic technical diagnostics, not a playable game.");
            return 0;
        }

        if (args is ["--client-chain"])
        {
            try { SD2.Presentation.ClientScenario.WriteReference(output); return 0; }
            catch (Exception ex) { error.WriteLine("Client reference failed: " + ex.Message); return 1; }
        }

        if (args is ["--version"])
        {
            output.WriteLine(typeof(Program).Assembly.GetName().Version!.ToString(3));
            return 0;
        }

        if (args.Length != 0 && args[0].StartsWith("--replay-", StringComparison.Ordinal))
            return ReplayDemo.Cli(args, output, error);

        if (args.Length != 0 && args[0].StartsWith("--snapshot-", StringComparison.Ordinal))
            return SnapshotDemo.Cli(args, output, error);

        if (args.Length != 0 && args[0].StartsWith("--rules-", StringComparison.Ordinal))
            return RulesCli.Run(args, output, error);

        if (args is ["--session-demo"])
        {
            try { SessionDemo.Run(output); return 0; }
            catch (Exception ex) { error.WriteLine("Session demo failed: " + ex.Message); return 1; }
        }

        if (args is ["--verify"] or ["--validate"])
        {
            try
            {
                FoundationValidation.Verify(output);
                if (args[0] == "--validate")
                {
                    FoundationBenchmark.Run(output, json: false, reverse: false);
                    output.WriteLine("SD2_PHASE01_PASS");
                }
                return 0;
            }
            catch (Exception ex) { error.WriteLine("Foundation validation failed: " + ex.Message); return 1; }
        }

        if (args.Length > 0 && args[0] == "--chain")
        {
            // Fixed grammar; optional --reverse always follows the optional seed.
            bool reverse = args[^1] == "--reverse";
            var chainArgs = reverse ? args[..^1] : args;
            ulong chainSeed = 42;
            if (chainArgs is not (["--chain"] or ["--chain", "--seed", _]) ||
                (chainArgs.Length == 3 && !TrySeed(chainArgs[2], out chainSeed)))
            {
                error.WriteLine("Invalid chain arguments. Use --chain [--seed <uint64>] [--reverse].");
                return 2;
            }
            try { FoundationValidation.Chain(chainSeed, reverse, output); return 0; }
            catch (Exception ex) { error.WriteLine("Hash chain failed: " + ex.Message); return 1; }
        }

        if (args is ["--bench"] or ["--bench", "--json"] or ["--bench", "--reverse"] or
            ["--bench", "--json", "--reverse"])
        {
            try
            {
                FoundationBenchmark.Run(output, args.Contains("--json"), args.Contains("--reverse"));
                return 0;
            }
            catch (Exception ex) { error.WriteLine("Benchmark failed: " + ex.Message); return 1; }
        }

        if (args is ["--ecs"])
        {
            try { EcsDemo.Run(output); return 0; }
            catch (Exception ex) { error.WriteLine("ECS demo failed: " + ex.Message); return 1; }
        }

        if (args is ["--sim"] or ["--sim", "--seed", _])
        {
            ulong simSeed = 42;
            if (args.Length == 3 && !TrySeed(args[2], out simSeed))
            {
                error.WriteLine("Invalid seed. Expected unsigned 64-bit decimal text.");
                return 2;
            }
            try { SimulationDemo.Run(simSeed, output); return 0; }
            catch (Exception ex) { error.WriteLine("Simulation demo failed: " + ex.Message); return 1; }
        }

        ulong seed = 42;
        if (args is ["--demo", "--seed", var seedText])
        {
            if (!TrySeed(seedText, out seed))
            {
                error.WriteLine("Invalid seed. Expected unsigned 64-bit decimal text.");
                return 2;
            }
        }
        else if (args is not ([] or ["--demo"]))
        {
            error.WriteLine("Unknown arguments. Use --help.");
            return 2;
        }

        try
        {
            Demonstrate(seed, output);
            return 0;
        }
        catch (Exception ex)
        {
            error.WriteLine("Foundation demo failed: " + ex.Message);
            return 1;
        }
    }

    private static bool TrySeed(string text, out ulong seed)
    {
        seed = 0;
        return text.Length != 0 && text.All(c => c >= '0' && c <= '9') &&
            ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out seed);
    }

    private static void Demonstrate(ulong seed, TextWriter output)
    {
        output.WriteLine("Supreme Defense 2 - Foundation (01.1)");
        output.WriteLine("Numeric demonstration only; no ECS or gameplay yet.");
        output.WriteLine("entity_id=" + new EntityId(1));
        var tick = Tick.Zero;
        var rate = new RateAccumulator(RateAccumulator.DefaultTicksPerSecond);
        var fractional = new RateAccumulator(rate.TicksPerSecond);
        var negative = new RateAccumulator(rate.TicksPerSecond);
        Fixed6 energy = Fixed6.Zero, fraction = Fixed6.Zero, debt = Fixed6.Zero;
        for (int i = 0; i < rate.TicksPerSecond; i++)
        {
            var (delta, next) = rate.Step(Fixed6.FromInt64(100));
            rate = next;
            energy += delta;
            var (fractionDelta, fractionNext) = fractional.Step(Fixed6.Parse("1.000001"));
            fractional = fractionNext;
            fraction += fractionDelta;
            var (debtDelta, debtNext) = negative.Step(Fixed6.Parse("-1.000001"));
            negative = debtNext;
            debt += debtDelta;
            tick = tick.Next();
        }

        if (energy != Fixed6.FromInt64(100) || fraction != Fixed6.Parse("1.000001") ||
            debt != Fixed6.Parse("-1.000001") || rate.Remainder != 0 ||
            fractional.Remainder != 0 || negative.Remainder != 0)
            throw new InvalidOperationException("Rate conservation check failed.");

        output.WriteLine("ticks=" + tick);
        output.WriteLine("energy_100_per_second=" + energy);
        output.WriteLine("fractional_1.000001_per_second=" + fraction);
        output.WriteLine("negative_rate=" + debt);

        var bounds = new GridBounds(4096, 4096);
        if (!bounds.TryWorldToCell(new Vec2(Fixed6.Parse("4095.999999"), Fixed6.Parse("4095.999999")), out var cell) ||
            bounds.ToIndex(cell) != bounds.CellCount - 1 ||
            bounds.TryWorldToCell(new Vec2(new Fixed6(-1), Fixed6.Zero), out _))
            throw new InvalidOperationException("Geometry check failed.");
        output.WriteLine("grid_cells=" + bounds.CellCount.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("last_cell_index=" + bounds.ToIndex(cell).ToString(CultureInfo.InvariantCulture));

        var random = new Pcg32(seed, 54);
        var vector = new uint[6];
        for (int i = 0; i < vector.Length; i++)
            vector[i] = random.NextUInt32();

        if (seed == 42 && !vector.SequenceEqual(new uint[]
            { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e }))
            throw new InvalidOperationException("PCG reference vector mismatch.");

        var restored = Pcg32.FromState(random.State, random.Increment);
        if (random.NextUInt32() != restored.NextUInt32() || random.State != restored.State)
            throw new InvalidOperationException("PCG restore check failed.");

        output.WriteLine("pcg_seed=" + seed.ToString(CultureInfo.InvariantCulture) + " stream=54");
        output.WriteLine("pcg_vector=" + string.Join(" ", vector.Select(value => value.ToString("x8", CultureInfo.InvariantCulture))));
        output.WriteLine("pcg_restore=ok");
        output.WriteLine("SD2_FOUNDATION_PASS");
    }
}
