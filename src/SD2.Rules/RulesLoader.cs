// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using static SD2.Rules.RulesFields;
using static SD2.Rules.StrictJson;

namespace SD2.Rules;

public static class RulesLoader
{
    // Defensive input/expansion limits for 02.1, not final map/entity/gameplay caps.
    public const int MaxDocumentBytes = 4 * 1024 * 1024;
    public const int MaxJsonDepth = 48;
    public const int MaxPatches = 32;
    public const int MaxDefinitions = 4096;
    public const int MaxChildrenPerDefinition = 256;
    public const int MaxDefinitionDepth = 64;
    public const int MaxExpandedEntities = 10_000;

    public static RulesPackage LoadDefault(params ReadOnlyMemory<byte>[] patches) =>
        Load(Resource("SD2.Rules.Default"), patches);
    public static string ExportSchema() => Encoding.UTF8.GetString(Resource("SD2.Rules.Schema"));

    public static RulesPackage Load(ReadOnlyMemory<byte> fullRules, params ReadOnlyMemory<byte>[] patches)
    {
        ArgumentNullException.ThrowIfNull(patches);
        if (patches.Length > MaxPatches)
            throw Error(RulesError.LimitExceeded, "patches", "", "Too many patches.");
        var root = Parse(fullRules, "base");
        // Identity/version are mandatory on the base itself and cannot be patched.
        ValidateIdentity(root, "base");
        if (!root.TryGetPropertyValue("entities", out var baseEntities))
            throw Error(RulesError.MissingField, "base", "/entities", "Full base requires entities.");
        if (baseEntities is not JsonObject)
            throw Error(RulesError.InvalidShape, "base", "/entities", "Expected object.");
        for (int i = 0; i < patches.Length; i++)
        {
            var source = "patch[" + (i + 1).ToString(CultureInfo.InvariantCulture) + "]";
            var patch = Parse(patches[i], source);
            foreach (var key in new[] { "schemaVersion", "id" })
                if (patch.ContainsKey(key))
                    throw Error(RulesError.ProtectedField, source, Pointer("", key), "Root identity/version cannot be patched.");
            Merge(root, patch);
            // Bound combined input, not only individual files. Intermediate refs
            // may be unresolved until all patches have been applied.
            if (Encode(root, false).Length > MaxDocumentBytes)
                throw Error(RulesError.LimitExceeded, source, "", "Merged document exceeds byte limit.");
        }
        return Build(root);
    }

    private static void ValidateIdentity(JsonObject root, string source)
    {
        if (!root.TryGetPropertyValue("schemaVersion", out var version))
            throw Error(RulesError.MissingField, source, "/schemaVersion", "Required field missing.");
        if (version is not JsonValue v || !v.TryGetValue<long>(out var n) || n != RulesPackage.SchemaVersion)
            throw Error(RulesError.UnsupportedSchema, source, "/schemaVersion", "Only schemaVersion 1 is supported.");
        if (!root.TryGetPropertyValue("id", out var id))
            throw Error(RulesError.MissingField, source, "/id", "Required field missing.");
        if (id is not JsonValue s || !s.TryGetValue<string>(out var text) || !DefinitionId.TryParse(text, out _))
            throw Error(RulesError.InvalidId, source, "/id", "Expected lowercase namespaced rules ID.");
    }

    private static RulesPackage Build(JsonObject root)
    {
        Exact(root, "", "schemaVersion", "id", "entities");
        var id = Id(Text(root["id"], "/id"), "/id");
        var entities = Object(root["entities"], "/entities");
        if (entities.Count is < 1 or > MaxDefinitions)
            throw Fail(RulesError.LimitExceeded, "/entities", "Expected 1..4096 definitions.");
        var definitions = new Dictionary<DefinitionId, EntityDefinition>();
        foreach (var (key, value) in entities.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            string path = Pointer("/entities", key);
            var definitionId = Id(key, path);
            var obj = Object(value, path);
            Exact(obj, path, "components", "children");
            string componentsPath = Pointer(path, "components"), childrenPath = Pointer(path, "children");
            var builder = ComponentRegistry.Decode(Object(obj["components"], componentsPath), componentsPath);
            var children = Array(obj["children"], childrenPath);
            if (children.Count > MaxChildrenPerDefinition)
                throw Fail(RulesError.LimitExceeded, childrenPath, "Too many children.");
            var refs = new DefinitionId[children.Count];
            for (int i = 0; i < children.Count; i++)
            {
                string p = Pointer(childrenPath, i.ToString(CultureInfo.InvariantCulture));
                refs[i] = Id(Text(children[i], p), p);
            }
            definitions.Add(definitionId, new(definitionId, builder.Kind!.Value, builder.Position, builder.Velocity, refs, builder.Wallet, builder.Deploy));
        }

        ValidateGraph(definitions);
        foreach (var definition in definitions.Values)
        {
            if (definition.Deploy is not { } deploy) continue;
            string path = Pointer(Pointer(Pointer(Pointer("/entities", definition.Id.ToString()), "components"), "core:deploy"), "definition");
            if (!definitions.TryGetValue(deploy.Definition, out var target))
                throw Fail(RulesError.UnknownDefinition, path, "Unknown deploy definition.");
            if (target.Kind is DefinitionKind.Player or DefinitionKind.Team || target.InitialPosition is null)
                throw Fail(RulesError.InvalidValue, path, "Deploy target must be a non-player/team with position.");
        }
        // Reconstruct from only validated typed fields. Canonical and readable
        // exports use the same normalized model and ordinal object sorting.
        var normalized = new JsonObject();
        foreach (var definition in definitions.Values)
        {
            var children = new JsonArray();
            foreach (var child in definition.Children) children.Add(child.ToString());
            normalized.Add(definition.Id.ToString(), new JsonObject
            {
                ["components"] = ComponentRegistry.Encode(definition), ["children"] = children
            });
        }
        var document = new JsonObject
        {
            ["schemaVersion"] = RulesPackage.SchemaVersion, ["id"] = id.ToString(), ["entities"] = normalized
        };
        var canonical = Encode(document, false);
        var pretty = Encode(document, true);
        if (canonical.Length > MaxDocumentBytes || pretty.Length + 1 > MaxDocumentBytes)
            throw Fail(RulesError.LimitExceeded, "", "Normalized export exceeds document byte limit.");
        return new(id, definitions.Values, Encoding.UTF8.GetString(canonical), Encoding.UTF8.GetString(pretty) + "\n");
    }

    private static void ValidateGraph(Dictionary<DefinitionId, EntityDefinition> definitions)
    {
        var memo = new Dictionary<DefinitionId, (int Size, int Height)>();
        var visiting = new HashSet<DefinitionId>();
        (int Size, int Height) Visit(DefinitionId id, string path, int depth)
        {
            if (visiting.Contains(id))
                throw Fail(RulesError.DefinitionCycle, path, "Recursive child definition.");
            if (depth > MaxDefinitionDepth)
                throw Fail(RulesError.LimitExceeded, path, "Definition depth exceeds limit.");
            if (memo.TryGetValue(id, out var known))
            {
                if (depth - 1 + known.Height > MaxDefinitionDepth)
                    throw Fail(RulesError.LimitExceeded, path, "Definition depth exceeds limit.");
                return known;
            }
            if (!definitions.TryGetValue(id, out var definition))
                throw Fail(RulesError.UnknownDefinition, path, "Unknown child definition " + id + ".");
            visiting.Add(id);
            int size = 1, height = 1;
            for (int i = 0; i < definition.Children.Count; i++)
            {
                var child = definition.Children[i];
                string p = Pointer(Pointer(Pointer("/entities", id.ToString()), "children"), i.ToString(CultureInfo.InvariantCulture));
                if (definitions.TryGetValue(child, out var childDefinition) &&
                    childDefinition.Kind is DefinitionKind.Player or DefinitionKind.Team)
                    throw Fail(RulesError.InvalidValue, p, "Player and Team must be structural roots.");
                var subtree = Visit(child, p, depth + 1);
                size += subtree.Size;
                if (size > MaxExpandedEntities)
                    throw Fail(RulesError.LimitExceeded, p, "Expanded child count exceeds limit.");
                height = Math.Max(height, subtree.Height + 1);
            }
            visiting.Remove(id);
            return memo[id] = (size, height);
        }
        foreach (var id in definitions.Keys)
            Visit(id, Pointer("/entities", id.ToString()), 1);
    }

    private static byte[] Resource(string name)
    {
        using var stream = typeof(RulesLoader).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing embedded resource " + name);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
