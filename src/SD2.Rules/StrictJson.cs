// SPDX-License-Identifier: Apache-2.0
using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SD2.Rules;

internal static class StrictJson
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    internal static string Pointer(string path, string key) =>
        path + "/" + key.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    internal static RulesValidationException Error(RulesError code, string source, string path, string detail) =>
        new(code, source, path, detail);

    internal static JsonObject Parse(ReadOnlyMemory<byte> data, string source)
    {
        if (data.Length > RulesLoader.MaxDocumentBytes)
            throw Error(RulesError.LimitExceeded, source, "", "Document exceeds byte limit.");
        if (data.Span.StartsWith(new byte[] { 0xef, 0xbb, 0xbf })) data = data[3..];
        try
        {
            _ = Utf8.GetCharCount(data.Span); // reject invalid UTF-8 rather than replacement
            using var doc = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = RulesLoader.MaxJsonDepth });
            return Convert(doc.RootElement, source, "") as JsonObject
                ?? throw Error(RulesError.InvalidShape, source, "", "Root must be an object.");
        }
        catch (JsonException)
        {
            throw Error(RulesError.InvalidJson, source, "", "Malformed JSON or excessive nesting.");
        }
        catch (DecoderFallbackException)
        {
            throw Error(RulesError.InvalidJson, source, "", "Invalid UTF-8.");
        }
        catch (InvalidOperationException)
        {
            throw Error(RulesError.InvalidJson, source, "", "Invalid JSON string encoding.");
        }
    }

    // One traversal detects duplicate decoded keys (including escaped spellings)
    // before constructing a mutable DOM. Validate number grammar even in an
    // earlier patch that is later overwritten.
    private static JsonNode? Convert(JsonElement e, string source, string path)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                var obj = new JsonObject();
                foreach (var p in e.EnumerateObject())
                {
                    var childPath = Pointer(path, p.Name);
                    if (obj.ContainsKey(p.Name))
                        throw Error(RulesError.DuplicateKey, source, childPath, "Repeated property.");
                    obj.Add(p.Name, Convert(p.Value, source, childPath));
                }
                return obj;
            case JsonValueKind.Array:
                var arr = new JsonArray();
                foreach (var item in e.EnumerateArray())
                    arr.Add(Convert(item, source, Pointer(path, arr.Count.ToString(CultureInfo.InvariantCulture))));
                return arr;
            case JsonValueKind.String: return JsonValue.Create(e.GetString());
            case JsonValueKind.True: return JsonValue.Create(true);
            case JsonValueKind.False: return JsonValue.Create(false);
            case JsonValueKind.Null: return null;
            case JsonValueKind.Number:
                if (!e.TryGetInt64(out long n) || n is < -9007199254740991L or > 9007199254740991L ||
                    e.GetRawText() != n.ToString(CultureInfo.InvariantCulture))
                    throw Error(RulesError.InvalidNumber, source, path, "Expected canonical safe integer token; decimals are strings.");
                return JsonValue.Create(n);
            default: throw Error(RulesError.InvalidJson, source, path, "Unexpected token.");
        }
    }

    internal static void Merge(JsonObject target, JsonObject patch)
    {
        foreach (var (key, value) in patch)
        {
            if (value is null) { target.Remove(key); continue; }
            if (value is JsonObject patchObject)
            {
                if (target[key] is not JsonObject targetObject)
                {
                    targetObject = new JsonObject();
                    target[key] = targetObject;
                }
                Merge(targetObject, patchObject);
            }
            else target[key] = value.DeepClone(); // arrays/scalars replace entirely
        }
    }

    internal static byte[] Encode(JsonObject root, bool indented)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = indented }))
            Write(root, writer);
        return buffer.WrittenSpan.ToArray();
    }

    private static void Write(JsonNode? n, Utf8JsonWriter writer)
    {
        if (n is JsonObject obj)
        {
            writer.WriteStartObject();
            foreach (var (key, value) in obj.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                writer.WritePropertyName(key);
                Write(value, writer);
            }
            writer.WriteEndObject();
        }
        else if (n is JsonArray arr)
        {
            writer.WriteStartArray();
            foreach (var value in arr) Write(value, writer);
            writer.WriteEndArray();
        }
        else if (n is null) writer.WriteNullValue();
        else n.WriteTo(writer);
    }
}
