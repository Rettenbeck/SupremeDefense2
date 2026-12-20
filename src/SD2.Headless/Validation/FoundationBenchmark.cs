// SPDX-License-Identifier: Apache-2.0
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using SD2.Simulation;
using static SD2.Headless.Validation.FoundationScenario;

namespace SD2.Headless.Validation;

// Deliberately isolated from the authoritative simulation. Stopwatch, GC and
// Process values are measurements only and cannot affect a command or a tick.
internal static class FoundationBenchmark
{
    private sealed record Sample(int Tick, double Milliseconds, long AllocatedBytes);
    private sealed record Result(int Agents, int BaseEntities, int PeakEntities, int WarmupTicks, int MeasuredTicks,
        string ChainSha256, string FinalStateHash, double P50Ms, double P95Ms, double P99Ms, double MaxMs,
        double MeanMs, double MeanAllocatedBytes, long TotalAllocatedBytes, int Gen0, int Gen1, int Gen2,
        long WorkingSetBeforeBytes, long WorkingSetAfterBytes, long ProcessPeakWorkingSetBytes,
        double ProcessCpuMs, double SampleLoopElapsedMs, Sample[] Samples);
    private sealed record Report(string Runtime, string Os, string Architecture, int LogicalProcessors,
        bool ServerGc, string Configuration, bool ReverseInsertion, ulong Seed, int TicksPerSecond, Result[] Cases);

    internal static void Run(TextWriter output, bool json, bool reverse)
    {
        Result[] results = [Measure(1000, reverse), Measure(10000, reverse)];
        if (json)
        {
            var report = new Report(RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription,
                RuntimeInformation.ProcessArchitecture.ToString(), Environment.ProcessorCount,
                System.Runtime.GCSettings.IsServerGC,
#if DEBUG
                "Debug",
#else
                "Release",
#endif
                reverse, DefaultSeed, 30, results);
            output.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        output.WriteLine("Supreme Defense 2 - Foundation Benchmark (01.4)");
        output.WriteLine("Synthetic movement + typed commands + full immutable frame + SHA256 per tick.");
        output.WriteLine("90 warmup ticks; 300 measured ticks; seed=42; target_tick_budget_ms=33.333");
        foreach (var r in results)
        {
            output.WriteLine(FormattableString.Invariant($"agents={r.Agents} base_entities={r.BaseEntities} peak_entities={r.PeakEntities}"));
            output.WriteLine(FormattableString.Invariant($"step_ms: p50={r.P50Ms:F3} p95={r.P95Ms:F3} p99={r.P99Ms:F3} max={r.MaxMs:F3} mean={r.MeanMs:F3}"));
            output.WriteLine(FormattableString.Invariant($"allocated_bytes_per_tick={r.MeanAllocatedBytes:F0} gc={r.Gen0}/{r.Gen1}/{r.Gen2}"));
            output.WriteLine(FormattableString.Invariant($"working_set_mib_before={r.WorkingSetBeforeBytes / 1048576d:F1} after={r.WorkingSetAfterBytes / 1048576d:F1} process_peak={r.ProcessPeakWorkingSetBytes / 1048576d:F1}"));
            output.WriteLine(FormattableString.Invariant($"sample_loop_cpu_ms={r.ProcessCpuMs:F1} elapsed_ms={r.SampleLoopElapsedMs:F1}"));
            output.WriteLine("chain_sha256=" + r.ChainSha256);
            output.WriteLine("final_state_hash=" + r.FinalStateHash);
            output.WriteLine("independent_oracle=ok");
        }
        output.WriteLine("SD2_BENCH_PASS");
    }

    private static Result Measure(int agents, bool reverse)
    {
        using var match = Start(agents, DefaultSeed, reverse);
        using var chain = new ChainDigest();
        chain.Add(match.CurrentFrame);
        // Prebuild typed batches outside sampling; actual validation/application
        // and all per-Step allocations remain inside the measured section.
        var batches = Enumerable.Range(1, Warmup + Samples).Select(t => Batch(agents, t)).ToArray();
        for (int t = 1; t <= Warmup; t++)
        {
            var step = match.Step(batches[t - 1]);
            CheckStep(step, agents, t);
            chain.Add(step.Frame);
        }

        using var process = Process.GetCurrentProcess();
        process.Refresh();
        long wsBefore = process.WorkingSet64;
        var samples = new Sample[Samples];
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        var cpuBefore = process.TotalProcessorTime;
        long loopStart = Stopwatch.GetTimestamp();
        for (int i = 0; i < Samples; i++)
        {
            int t = Warmup + i + 1;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            StepResult step = match.Step(batches[t - 1]);
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            samples[i] = new(t, ms, allocated);
            // Correctness checks and digest accumulation are outside per-step timing.
            CheckStep(step, agents, t);
            chain.Add(step.Frame);
        }
        double elapsed = Stopwatch.GetElapsedTime(loopStart).TotalMilliseconds;
        double cpu = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
        gen0 = GC.CollectionCount(0) - gen0;
        gen1 = GC.CollectionCount(1) - gen1;
        gen2 = GC.CollectionCount(2) - gen2;
        process.Refresh();
        long wsAfter = process.WorkingSet64, peak = process.PeakWorkingSet64;
        CheckAgents(match.CurrentFrame, agents);
        string digest = chain.Finish();
        FoundationValidation.CheckDigest(digest, agents, DefaultSeed, Warmup + Samples);
        var sorted = samples.Select(s => s.Milliseconds).Order().ToArray();
        // Nearest rank over the 300 measured samples, not interpolation.
        double P(double p) => sorted[(int)Math.Ceiling(p * sorted.Length) - 1];
        long totalAlloc = samples.Sum(s => s.AllocatedBytes);
        return new(agents, agents + 7, agents + 9, Warmup, Samples, digest, match.CurrentFrame.StateHash,
            P(.50), P(.95), P(.99), sorted[^1], sorted.Average(), (double)totalAlloc / Samples, totalAlloc,
            gen0, gen1, gen2, wsBefore, wsAfter, peak, cpu, elapsed, samples);
    }
}
