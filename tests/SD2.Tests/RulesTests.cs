// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Simulation;

namespace SD2.Tests;

public sealed class RulesTests
{
    private static byte[] Bytes(string json) => Encoding.UTF8.GetBytes(json);
    private static DefinitionId D(string id) => DefinitionId.Parse(id);
    private static EntityId E(ulong id) => new(id);
    private const string Minimal = """
        {"schemaVersion":1,"id":"lab:alternative","entities":{"lab:agent":{
          "children":[],"components":{"core:kind":{"value":"generic"},
          "core:position":{"x":"0","y":"0"},"core:motion":{"velocityX":"2.500000","velocityY":"-1.000001"}}}}}
        """;

    [Fact]
    public void EmbeddedDefaultsRoundTripAndCultureIndependentCanonicalBytes()
    {
        var original = RulesLoader.LoadDefault();
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var exported = RulesLoader.Load(Bytes(original.ExportJson()));
            Assert.Equal(original.RulesHash, exported.RulesHash);
            Assert.Equal(original.CanonicalJson, exported.CanonicalJson);
            Assert.Equal(original.ExportJson(), exported.ExportJson());
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Bytes(original.CanonicalJson))), original.RulesHash);
            Assert.Equal(6, original.Definitions.Count);
            Assert.Equal("1.000001", original.Get(D("core:fixture_agent")).VelocityPerSecond!.Value.X.ToString());
            using var schema = JsonDocument.Parse(RulesLoader.ExportSchema());
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public void AlternativeBaseReplacesDefaultsAndNormalizesPropertyOrderEscapesAndDecimals()
    {
        var a = RulesLoader.Load(Bytes(Minimal));
        var b = RulesLoader.Load(Bytes("""
            {"entities":{"lab:agent":{"components":{
              "core:motion":{"velocityY":"-1.000001","velocityX":"02.5"},
              "core:position":{"y":"-0.000000","x":"00"},"core:kind":{"value":"g\u0065neric"}},"children":[]}},
              "id":"lab:alternative","schemaVersion":1}
            """));
        Assert.Single(a.Definitions);
        Assert.False(a.TryGet(D("core:fixture_agent"), out _));
        Assert.Equal(a.CanonicalJson, b.CanonicalJson);
        Assert.Equal(a.RulesHash, b.RulesHash);
        Assert.Contains("\"velocityX\":\"2.5\"", a.CanonicalJson);
    }

    [Fact]
    public void OrderedPatchesReplaceArraysRemoveAndAddDefinitionsWithoutMutatingBase()
    {
        var a = Bytes("""
            {"entities":{"core:fixture_agent":{"components":{"core:motion":{"velocityX":"4"}}},
              "core:fixture_tower":{"children":["core:fixture_weapon","core:fixture_weapon"]},
              "core:fixture_unused":null}}
            """);
        var b = Bytes("""
            {"entities":{"core:fixture_agent":{"components":{"core:motion":{"velocityX":"5"}}},
              "core:fixture_tower":{"children":["lab:weapon","core:fixture_weapon"]},
              "lab:weapon":{"components":{"core:kind":{"value":"weapon"}},"children":[]}}}
            """);
        var original = RulesLoader.LoadDefault();
        var ab = RulesLoader.LoadDefault(a, b);
        var ba = RulesLoader.LoadDefault(b, a);
        var tower = D("core:fixture_tower");
        var agent = D("core:fixture_agent");
        Assert.Equal(new[]{D("lab:weapon"), D("core:fixture_weapon")}, ab.Get(tower).Children);
        Assert.Equal(new[]{D("core:fixture_weapon"), D("core:fixture_weapon")}, ba.Get(tower).Children);
        Assert.Equal("5", ab.Get(agent).VelocityPerSecond!.Value.X.ToString());
        Assert.Equal("4", ba.Get(agent).VelocityPerSecond!.Value.X.ToString());
        Assert.Equal("-1.000001", ab.Get(agent).VelocityPerSecond!.Value.Y.ToString());
        Assert.NotEqual(ab.RulesHash, ba.RulesHash);
        Assert.False(ab.TryGet(D("core:fixture_unused"), out _));
        Assert.True(original.TryGet(D("core:fixture_unused"), out _));
        Assert.Single(original.Get(tower).Children);
        Array.Fill(a, (byte)0);
        Array.Fill(b, (byte)0);
        Assert.Equal(ab.RulesHash, RulesLoader.Load(Bytes(ab.ExportJson())).RulesHash);
        Assert.Throws<NotSupportedException>(() => ((IList<EntityDefinition>)ab.Definitions)[0] = original.Definitions[0]);
        Assert.Throws<NotSupportedException>(() => ((IList<DefinitionId>)ab.Get(tower).Children)[0] = agent);
    }

    [Fact]
    public void ReferenceResolutionOccursAfterAllPatchesAndArrayOrderIsAuthoritative()
    {
        var first = Bytes("""{"entities":{"core:fixture_tower":{"children":["lab:weapon","core:fixture_weapon"]}}}""");
        var second = Bytes("""{"entities":{"lab:weapon":{"children":[],"components":{"core:kind":{"value":"weapon"}}}}}""");
        Assert.Throws<RulesValidationException>(() => RulesLoader.LoadDefault(first));
        var a = RulesLoader.LoadDefault(first, second);
        var reverse = RulesLoader.LoadDefault(second, Bytes("""{"entities":{"core:fixture_tower":{"children":["core:fixture_weapon","lab:weapon"]}}}"""));
        Assert.NotEqual(a.RulesHash, reverse.RulesHash);
    }

    [Theory]
    [InlineData("{\"id\":\"core:standard\"}", RulesError.ProtectedField, "/id")]
    [InlineData("{\"schemaVersion\":1}", RulesError.ProtectedField, "/schemaVersion")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":1.5}}}}}", RulesError.InvalidNumber, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":\"1.0000001\"}}}}}", RulesError.InvalidValue, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":\"9223372036854.775808\"}}}}}", RulesError.InvalidValue, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":\"1,5\"}}}}}", RulesError.InvalidValue, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":1}}}}}", RulesError.InvalidShape, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"velocityX\":null}}}}}", RulesError.MissingField, "/entities/core:fixture_agent/components/core:motion/velocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:motion\":{\"VelocityX\":\"2\"}}}}}", RulesError.UnknownField, "/entities/core:fixture_agent/components/core:motion/VelocityX")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"mod:code\":{}}}}}", RulesError.UnknownComponent, "/entities/core:fixture_agent/components/mod:code")]
    [InlineData("{\"entities\":{\"core:fixture_agent\":{\"components\":{\"core:position\":null}}}}", RulesError.InvalidValue, "/entities/core:fixture_agent/components/core:motion")]
    [InlineData("{\"entities\":{\"core:fixture_tower\":{\"children\":[\"lab:absent\"]}}}", RulesError.UnknownDefinition, "/entities/core:fixture_tower/children/0")]
    [InlineData("{\"entities\":{\"core:fixture_tower\":{\"children\":[\"core:fixture_tower\"]}}}", RulesError.DefinitionCycle, "/entities/core:fixture_tower/children/0")]
    [InlineData("{\"entities\":{\"core:fixture_tower\":{\"children\":[\"core:player\"]}}}", RulesError.InvalidValue, "/entities/core:fixture_tower/children/0")]
    [InlineData("{\"entities\":{\"Core:no\":{\"children\":[],\"components\":{\"core:kind\":{\"value\":\"generic\"}}}}}", RulesError.InvalidId, "/entities/Core:no")]
    [InlineData("{\"entitys\":{}}", RulesError.UnknownField, "/entitys")]
    [InlineData("{\"entities\":null}", RulesError.MissingField, "/entities")]
    [InlineData("{\"entities\":[]}", RulesError.InvalidShape, "/entities")]
    [InlineData("{\"entities\":{\"core:fixture_weapon\":null}}", RulesError.UnknownDefinition, "/entities/core:fixture_tower/children/0")]
    public void InvalidPatchesRejectWithFieldPath(string patch, RulesError code, string path)
    {
        var ex = Assert.Throws<RulesValidationException>(() => RulesLoader.LoadDefault(Bytes(patch)));
        Assert.Equal(code, ex.Code);
        Assert.Equal(path, ex.Path);
        Assert.Equal(code is RulesError.ProtectedField or RulesError.InvalidNumber ? "patch[1]" : "effective", ex.DocumentSource);
    }

    [Theory]
    [InlineData("{\"entities\":{},\"entit\\u0069es\":{}}", RulesError.DuplicateKey)]
    [InlineData("{\"entities\":{\"a\":null,\"a\":null}}", RulesError.DuplicateKey)]
    [InlineData("{\"x\":1e0}", RulesError.InvalidNumber)]
    [InlineData("{\"x\":-0}", RulesError.InvalidNumber)]
    [InlineData("{\"x\":9007199254740992}", RulesError.InvalidNumber)]
    [InlineData("{\"x\":true,}", RulesError.InvalidJson)]
    [InlineData("{/*comment*/}", RulesError.InvalidJson)]
    [InlineData("[]", RulesError.InvalidShape)]
    public void StrictParsingRejectsEvenOverwrittenEarlierPatch(string patch, RulesError error)
    {
        var ex = Assert.Throws<RulesValidationException>(() => RulesLoader.LoadDefault(Bytes(patch), Bytes("{}")));
        Assert.Equal(error, ex.Code);
        Assert.Equal("patch[1]", ex.DocumentSource);
    }

    [Fact]
    public void StrictBaseAndUtf8AndVersion()
    {
        Assert.Equal(RulesError.UnsupportedSchema, Assert.Throws<RulesValidationException>(
            () => RulesLoader.Load(Bytes(Minimal.Replace("\"schemaVersion\":1", "\"schemaVersion\":2", StringComparison.Ordinal)))).Code);
        Assert.Equal(RulesError.MissingField, Assert.Throws<RulesValidationException>(
            () => RulesLoader.Load(Bytes("""{"id":"core:a","schemaVersion":1}"""))).Code);
        Assert.Equal(RulesError.InvalidJson, Assert.Throws<RulesValidationException>(
            () => RulesLoader.Load(new byte[] { 0xff })).Code);
        var a = RulesLoader.Load(Bytes(Minimal));
        var bom = new byte[] {0xef,0xbb,0xbf}.Concat(Bytes(Minimal)).ToArray();
        Assert.Equal(a.RulesHash, RulesLoader.Load(bom).RulesHash);
    }

    [Fact]
    public void NumericLimitsAreExactAndOverflowRejects()
    {
        var doc = Minimal.Replace("2.500000", "9223372036854.775807", StringComparison.Ordinal)
            .Replace("-1.000001", "-9223372036854.775808", StringComparison.Ordinal);
        var definition = RulesLoader.Load(Bytes(doc)).Definitions[0];
        Assert.Equal(long.MaxValue, definition.VelocityPerSecond!.Value.X.Raw);
        Assert.Equal(long.MinValue, definition.VelocityPerSecond!.Value.Y.Raw);
    }

    [Fact]
    public void GraphDepthExpansionAndInputLimitsRejectBeforeWorldCreation()
    {
        Assert.Equal(RulesError.LimitExceeded, Assert.Throws<RulesValidationException>(
            () => RulesLoader.Load(new byte[RulesLoader.MaxDocumentBytes + 1])).Code);
        Assert.Equal(RulesError.LimitExceeded, Assert.Throws<RulesValidationException>(
            () => RulesLoader.LoadDefault(Enumerable.Repeat<ReadOnlyMemory<byte>>(Bytes("{}"), RulesLoader.MaxPatches + 1).ToArray())).Code);
        static byte[] Graph(int depth, int fanout)
        {
            var entities = new JsonObject();
            for (int i = 0; i < depth; i++)
            {
                var children = new JsonArray();
                if (i + 1 < depth)
                    for (int j = 0; j < fanout; j++) children.Add("lab:d" + (i + 1).ToString(CultureInfo.InvariantCulture));
                entities.Add("lab:d" + i.ToString(CultureInfo.InvariantCulture), new JsonObject
                {
                    ["children"] = children, ["components"] = new JsonObject { ["core:kind"] = new JsonObject { ["value"] = "generic" } }
                });
            }
            return Bytes(new JsonObject { ["id"] = "lab:graph", ["schemaVersion"] = 1, ["entities"] = entities }.ToJsonString());
        }
        Assert.Equal(RulesError.LimitExceeded, Assert.Throws<RulesValidationException>(() => RulesLoader.Load(Graph(65,1))).Code);
        Assert.Equal(RulesError.LimitExceeded, Assert.Throws<RulesValidationException>(() => RulesLoader.Load(Graph(15,2))).Code);
        var deep = RulesLoader.Load(Graph(64,1));
        using var match = SimulationMatch.StartFromRules(42, deep, [new(D("lab:d0"))]);
        Assert.Equal(64, match.CurrentFrame.Entities.Count);
    }

    [Fact]
    public void RulesIdentityIsBoundEvenIfUnusedDefinitionChangesAndLegacyCannotClaimDefinition()
    {
        var original = RulesLoader.LoadDefault();
        var modified = RulesLoader.LoadDefault(Bytes("""{"entities":{"core:fixture_unused":null}}"""));
        DefinitionSpawn[] roots = [new(D("core:fixture_agent"))];
        using var a = SimulationMatch.StartFromRules(42, original, roots);
        using var b = SimulationMatch.StartFromRules(42, modified, roots);
        Assert.Equal(a.CurrentFrame.Entities, b.CurrentFrame.Entities);
        Assert.NotEqual(a.CurrentFrame.StateHash, b.CurrentFrame.StateHash);
        var diff = Assert.Single(CanonicalState.Diff(a.CurrentFrame, b.CurrentFrame));
        Assert.Equal("rulesHash", diff.Path);
        Assert.Equal(original.RulesHash, a.CurrentFrame.RulesHash);
        Assert.Same(original, a.Rules);
        Assert.Throws<ArgumentException>(() => SimulationMatch.Start(42, a.CurrentFrame.Entities, 2));
        // Diagnostic 01.3 sample actions cannot bypass definition rules.
        var rejected = a.Step(new CommandBatch(new Tick(1),
            [new(1, new DeployMarkerCommand(E(1), E(1), Vec2.Zero))]));
        Assert.False(rejected.Committed);
        Assert.Equal(BatchError.UnsupportedCommand, rejected.Error);
        Assert.Equal(Tick.Zero, a.CurrentFrame.Tick);
    }

    [Fact]
    public void DefinitionReferenceIsHashedEvenWithIdenticalRuntimeComponents()
    {
        var rules = RulesLoader.LoadDefault(Bytes("""{"entities":{"lab:alias":{"children":[],"components":{"core:kind":{"value":"generic"}}}}}"""));
        using var a = SimulationMatch.StartFromRules(42,rules,[new(D("core:fixture_unused"))]);
        using var b = SimulationMatch.StartFromRules(42,rules,[new(D("lab:alias"))]);
        Assert.Equal(a.CurrentFrame.RulesHash,b.CurrentFrame.RulesHash);
        Assert.NotEqual(a.CurrentFrame.StateHash,b.CurrentFrame.StateHash);
        Assert.Equal("entities[1].sd2.definition.id",Assert.Single(CanonicalState.Diff(a.CurrentFrame,b.CurrentFrame)).Path);
    }

    [Fact]
    public void RealEcsInstancesOwnStateAndChildrenUseSeparateOwnership()
    {
        var rules = RulesLoader.LoadDefault(Bytes("""{"entities":{"core:fixture_tower":{"children":["core:fixture_weapon","core:fixture_weapon"]}}}"""));
        DefinitionSpawn[] roots =
        [
            new(D("core:team")), new(D("core:player"), Team:E(1)), new(D("core:fixture_tower"), Owner:E(2)),
            new(D("core:fixture_agent"), Owner:E(2)),
            new(D("core:fixture_agent"), new Vec2(Fixed6.FromInt64(110), Fixed6.FromInt64(200)), E(2))
        ];
        using var a = SimulationMatch.StartFromRules(42, rules, roots);
        using var b = SimulationMatch.StartFromRules(42, RulesLoader.Load(Bytes(rules.ExportJson())), roots);
        var start = a.CurrentFrame;
        Assert.Equal(7, start.Entities.Count);
        foreach (ulong child in new ulong[] {4,5})
        {
            Assert.True(start.TryInspect(E(child), out var row));
            Assert.Equal(E(3), row.Spec.Parent);
            Assert.True(row.Spec.Ownership.InheritsParent);
            Assert.Equal(D("core:fixture_weapon"), row.Spec.Definition);
        }
        for (ulong t = 1; t <= 30; t++)
        {
            Assert.True(a.Step(CommandBatch.Empty(new Tick(t))).Committed);
            Assert.True(b.Step(CommandBatch.Empty(new Tick(t))).Committed);
            Assert.Equal(a.CurrentFrame.StateHash, b.CurrentFrame.StateHash);
        }
        Assert.True(a.CurrentFrame.TryInspect(E(6), out var first));
        Assert.True(a.CurrentFrame.TryInspect(E(7), out var second));
        Assert.Equal(Fixed6.Parse("101.000001"), first.Spec.Position!.Value.X);
        Assert.Equal(Fixed6.Parse("111.000001"), second.Spec.Position!.Value.X);
        Assert.Equal(Fixed6.FromInt64(100), start.Entities[5].Spec.Position!.Value.X);
        Assert.Equal(Fixed6.FromInt64(100), rules.Get(D("core:fixture_agent")).InitialPosition!.Value.X);
        Assert.Throws<WorldRuleException>(() => SimulationMatch.StartFromRules(42,rules,[new(D("core:fixture_tower"),Owner:E(99))]));
        Assert.Throws<ArgumentException>(() => SimulationMatch.StartFromRules(42,rules,[new(D("core:fixture_weapon"),Vec2.Zero)]));
        Assert.Throws<KeyNotFoundException>(() => SimulationMatch.StartFromRules(42,rules,[new(D("lab:absent"))]));
    }
}
