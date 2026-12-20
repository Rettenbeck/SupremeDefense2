// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Nodes;
using SD2.Core.Numerics;
using static SD2.Rules.StrictJson;

namespace SD2.Rules;

internal static class RulesFields
{
    internal static RulesValidationException Fail(RulesError error, string path, string detail) =>
        Error(error, "effective", path, detail);

    internal static JsonObject Object(JsonNode? node, string path) => node as JsonObject
        ?? throw Fail(RulesError.InvalidShape, path, "Expected object.");
    internal static JsonArray Array(JsonNode? node, string path) => node as JsonArray
        ?? throw Fail(RulesError.InvalidShape, path, "Expected array.");

    internal static void Exact(JsonObject obj, string path, params string[] fields)
    {
        foreach (var key in obj.Select(x => x.Key).Order(StringComparer.Ordinal))
            if (!fields.Contains(key, StringComparer.Ordinal))
                throw Fail(RulesError.UnknownField, Pointer(path, key), "Unknown field.");
        foreach (string field in fields)
            if (!obj.ContainsKey(field))
                throw Fail(RulesError.MissingField, Pointer(path, field), "Required field missing.");
    }

    internal static string Text(JsonNode? node, string path) =>
        node is JsonValue value && value.TryGetValue<string>(out var s) && s is not null ? s
        : throw Fail(RulesError.InvalidShape, path, "Expected string.");

    internal static DefinitionId Id(string value, string path) =>
        DefinitionId.TryParse(value, out var id) ? id
        : throw Fail(RulesError.InvalidId, path, "Expected lowercase namespaced ID (max 96 ASCII characters).");

    internal static Fixed6 Fixed(JsonNode? value, string path)
    {
        string text = Text(value, path);
        if (!Fixed6.TryParse(text, out var result))
            throw Fail(RulesError.InvalidValue, path, "Expected exact in-range Fixed6 decimal string (max six fractional digits).");
        return result;
    }
}
