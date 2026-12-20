// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Simulation;

namespace SD2.Headless;

internal static class RulesCli
{
    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            switch (args[0])
            {
                case "--rules-demo" when args.Length == 1:
                    Demo(output);
                    return 0;
                case "--rules-schema" when args.Length == 2:
                    WriteNew(args[1], RulesLoader.ExportSchema());
                    output.WriteLine("SD2_RULES_SCHEMA_PASS");
                    return 0;
                case "--rules-export" when args.Length >= 2:
                    var export = LoadOptions(args, 2);
                    WriteNew(args[1], export.ExportJson());
                    output.WriteLine("rules_sha256=" + export.RulesHash);
                    output.WriteLine("SD2_RULES_EXPORT_PASS");
                    return 0;
                case "--rules-check":
                    var package = LoadOptions(args, 1);
                    Describe(package, output);
                    output.WriteLine("SD2_RULES_CHECK_PASS");
                    return 0;
                case "--rules-run" when args.Length >= 2:
                    if (!DefinitionId.TryParse(args[1], out var id))
                        throw new UsageException("Invalid definition ID.");
                    var rules = LoadOptions(args, 2);
                    if (!rules.TryGet(id, out _))
                        throw new ArgumentException("Unknown definition: " + id);
                    using (var match = SimulationMatch.StartFromRules(42, rules, [new(id)]))
                    {
                        output.WriteLine("rules_sha256=" + rules.RulesHash);
                        Advance(match, 30);
                        PrintFrame(match.CurrentFrame, output);
                        output.WriteLine("SD2_RULES_RUN_PASS");
                    }
                    return 0;
                default: throw new UsageException("Invalid Rules arguments. Use --help.");
            }
        }
        catch (UsageException ex) { error.WriteLine(ex.Message); return 2; }
        catch (Exception ex) when (ex is RulesValidationException or IOException or UnauthorizedAccessException or
                                      ArgumentException or InvalidOperationException or OverflowException)
        {
            error.WriteLine("Rules failed: " + ex.Message);
            return 1;
        }
    }

    private sealed class UsageException(string message) : Exception(message);

    private static RulesPackage LoadOptions(string[] args, int start)
    {
        string? baseFile = null;
        var patchFiles = new List<string>();
        // Grammar: [--base path] [--patch path]...; base cannot occur twice
        // or after a patch. Parse all options before doing I/O.
        for (int i = start; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new UsageException("Missing Rules file argument.");
            if (args[i] == "--base" && baseFile is null && patchFiles.Count == 0) baseFile = args[i + 1];
            else if (args[i] == "--patch")
            {
                if (patchFiles.Count >= RulesLoader.MaxPatches) throw new UsageException("Too many patches.");
                patchFiles.Add(args[i + 1]);
            }
            else throw new UsageException("Expected optional --base followed by ordered --patch arguments.");
        }

        // Snapshot each external file once. Read within the data loader's
        // per-document byte limit even when file size changes mid-read.
        var patches = patchFiles.Select(path => (ReadOnlyMemory<byte>)ReadBounded(path)).ToArray();
        return baseFile is null ? RulesLoader.LoadDefault(patches) : RulesLoader.Load(ReadBounded(baseFile), patches);
    }

    private static byte[] ReadBounded(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > RulesLoader.MaxDocumentBytes) throw new IOException("Rules input exceeds byte limit.");
        using var result = new MemoryStream();
        var buffer = new byte[8192];
        int n;
        while ((n = stream.Read(buffer)) != 0)
        {
            if (result.Length + n > RulesLoader.MaxDocumentBytes) throw new IOException("Rules input exceeds byte limit.");
            result.Write(buffer, 0, n);
        }
        return result.ToArray();
    }

    // Intentionally never overwrite an existing user file. File creation is
    // not yet the crash-safe snapshot staging contract (02.3).
    private static void WriteNew(string path, string content)
    {
        if (path.StartsWith("--", StringComparison.Ordinal)) throw new UsageException("Expected output filename.");
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(bytes);
    }

    private static byte[] Patch(string name)
    {
        using var stream = typeof(RulesCli).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing embedded demo patch.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static void Demo(TextWriter output)
    {
        var baseline = RulesLoader.LoadDefault();
        var a = Patch("SD2.Headless.PatchA");
        var b = Patch("SD2.Headless.PatchB");
        var patched = RulesLoader.LoadDefault(a, b);
        var reversed = RulesLoader.LoadDefault(b, a);
        var roundTrip = RulesLoader.Load(Encoding.UTF8.GetBytes(patched.ExportJson()));
        Check(roundTrip.RulesHash == patched.RulesHash && roundTrip.CanonicalJson == patched.CanonicalJson, "export/import identity");
        Check(baseline.RulesHash != patched.RulesHash && patched.RulesHash != reversed.RulesHash, "ordered patches");
        var agent = DefinitionId.Parse("core:fixture_agent");
        var tower = DefinitionId.Parse("core:fixture_tower");
        Check(baseline.Get(agent).VelocityPerSecond!.Value.X == Fixed6.Parse("1.000001") &&
              patched.Get(agent).VelocityPerSecond!.Value.X == Fixed6.Parse("3.25") &&
              reversed.Get(agent).VelocityPerSecond!.Value.X == Fixed6.Parse("2.5"), "motion value precedence");
        Check(baseline.Get(tower).Children.Count == 1 && patched.Get(tower).Children.Count == 2 &&
              patched.Get(tower).Children[1] == DefinitionId.Parse("lab:secondary_weapon") &&
              reversed.Get(tower).Children[1] == DefinitionId.Parse("core:fixture_weapon") &&
              baseline.TryGet(DefinitionId.Parse("core:fixture_unused"), out _) &&
              !patched.TryGet(DefinitionId.Parse("core:fixture_unused"), out _), "merge semantics");

        output.WriteLine("Supreme Defense 2 - Rules Foundation (02.1)");
        output.WriteLine("default_definitions=" + baseline.Definitions.Count.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("default_rules_sha256=" + baseline.RulesHash);
        output.WriteLine("patch_AB_rules_sha256=" + patched.RulesHash);
        output.WriteLine("patch_BA_rules_sha256=" + reversed.RulesHash);
        output.WriteLine("export_roundtrip=identical");
        output.WriteLine("velocity_x_default=1.000001");
        output.WriteLine("velocity_x_AB=3.25");
        output.WriteLine("velocity_x_BA=2.5");
        output.WriteLine("tower_children_default=1,AB=2");
        output.WriteLine("removed_definition=core:fixture_unused");
        output.WriteLine("added_definition=lab:secondary_weapon");

        DefinitionSpawn[] roots =
        [
            new(DefinitionId.Parse("core:team")),
            new(DefinitionId.Parse("core:player"), Team: new EntityId(1)),
            new(tower, Owner: new EntityId(2)),
            new(agent, Owner: new EntityId(2)),
            new(agent, PositionOverride: new Vec2(Fixed6.FromInt64(110), Fixed6.FromInt64(200)), Owner: new EntityId(2))
        ];
        using var first = SimulationMatch.StartFromRules(42, patched, roots);
        using var copy = SimulationMatch.StartFromRules(42, roundTrip, roots);
        var initial = first.CurrentFrame;
        Check(initial.Entities.Count == 7 && initial.RulesHash == patched.RulesHash &&
              initial.TryInspect(new(5), out var weapon) &&
              weapon.Spec.Parent == new EntityId(3) && weapon.Spec.Ownership == Ownership.Inherited &&
              weapon.Spec.Definition == DefinitionId.Parse("lab:secondary_weapon"), "actual ECS child");
        Check(initial.StateHash == copy.CurrentFrame.StateHash, "initial state hash");
        output.WriteLine("entities_at_start=7");
        output.WriteLine("child_5=lab:secondary_weapon,parent:3,owner:inherited");
        output.WriteLine("rules_state_hash_0=" + initial.StateHash);
        using var baselineMatch = SimulationMatch.StartFromRules(42, baseline, [new(agent)]);
        using var patchedMatch = SimulationMatch.StartFromRules(42, patched, [new(agent)]);
        Advance(baselineMatch, 30);
        Advance(patchedMatch, 30);
        Check(baselineMatch.CurrentFrame.Entities[0].Spec.Position!.Value.X == Fixed6.Parse("101.000001") &&
              patchedMatch.CurrentFrame.Entities[0].Spec.Position!.Value.X == Fixed6.Parse("103.25"), "real movement derives from rules");

        for (ulong t = 1; t <= 30; t++)
        {
            var batch = CommandBatch.Empty(new Tick(t));
            Check(first.Step(batch).Committed && copy.Step(batch).Committed && first.CurrentFrame.StateHash == copy.CurrentFrame.StateHash,
                "every tick matches after roundtrip");
        }
        Check(first.CurrentFrame.TryInspect(new(6), out var agent1) && agent1.Spec.Position!.Value.X == Fixed6.Parse("103.25") &&
              first.CurrentFrame.TryInspect(new(7), out var agent2) && agent2.Spec.Position!.Value.X == Fixed6.Parse("113.25") &&
              initial.TryInspect(new(6), out var old) && old.Spec.Position!.Value.X == Fixed6.FromInt64(100), "independent runtime instances");
        output.WriteLine("agent_default_x_after_30=101.000001");
        output.WriteLine("agent_patched_x_after_30=103.25");
        output.WriteLine("second_instance_x_after_30=113.25");
        output.WriteLine("rules_state_hash_30=" + first.CurrentFrame.StateHash);
        output.WriteLine("roundtrip_tick_hashes=31/31");
        output.WriteLine("SD2_RULES_PASS");
    }

    private static void Advance(SimulationMatch match, ulong ticks)
    {
        for (ulong t = 1; t <= ticks; t++) Check(match.Step(CommandBatch.Empty(new Tick(t))).Committed, "step");
    }

    private static void Describe(RulesPackage package, TextWriter output)
    {
        output.WriteLine("rules_id=" + package.Id);
        output.WriteLine("rules_sha256=" + package.RulesHash);
        output.WriteLine("definitions=" + package.Definitions.Count.ToString(CultureInfo.InvariantCulture));
    }

    private static void PrintFrame(SimulationFrame frame, TextWriter output)
    {
        output.WriteLine("tick=" + frame.Tick);
        foreach (var row in frame.Entities)
        {
            string position = row.Spec.Position is { } p ? p.X + "," + p.Y : "none";
            output.WriteLine("entity=" + row.Id + " definition=" + row.Spec.Definition +
                " parent=" + row.Spec.Parent + " position=" + position);
        }
        output.WriteLine("state_sha256=" + frame.StateHash);
    }

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException("Rules demo invariant failed: " + detail);
    }
}
