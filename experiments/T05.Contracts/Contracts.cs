using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SD2.Experiments.ModApi;

// Probe-only API; not a sandbox or stable public API.
public interface IMod
{
    void Register(IComponentRegistry registry);
}

public interface IComponentRegistry
{
    // One component codec and optional independent per-tick update.
    // The full engine will need explicit system scheduling and event APIs.
    void Register<T>(string typeId, Action<T> validate, Func<T, T>? step = null) where T : struct;
}

public readonly record struct Fixed6(long Raw)
{
    public const long Scale = 1_000_000;
    public static Fixed6 Parse(string s)
    {
        if (!Regex.IsMatch(s, @"^-?(0|[1-9][0-9]*)(\.[0-9]{1,6})?$", RegexOptions.CultureInvariant) ||
            !decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal d))
            throw new JsonException("Fixed6: expected decimal string with at most six fractional digits");
        try { return new(checked((long)(d * Scale))); }
        catch (OverflowException ex) { throw new JsonException("Fixed6 outside range", ex); }
    }
    public override string ToString() => ((decimal)Raw / Scale).ToString("0.######", CultureInfo.InvariantCulture);
}

public static class DataJson
{
    public const int LimitBytes = 4 * 1024 * 1024;
    public const long SafeInteger = 9_007_199_254_740_991L;
    public static JsonSerializerOptions Options { get; } = MakeOptions();
    private static JsonSerializerOptions MakeOptions()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
            MaxDepth = 48, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true
        };
        o.Converters.Add(new LongString());
        o.Converters.Add(new ULongString());
        o.Converters.Add(new FixedString());
        o.MakeReadOnly(populateMissingResolver: true);
        return o;
    }
    public static bool Id(string s) => Regex.IsMatch(s, @"\A[a-z][a-z0-9_.-]{0,62}:[a-z][a-z0-9_.-]{0,62}\z",
        RegexOptions.CultureInvariant);

    public static JsonNode Parse(string json) => Parse(Encoding.UTF8.GetBytes(json));
    public static JsonNode Parse(byte[] bytes)
    {
        if (bytes.Length > LimitBytes) throw new JsonException("document too large");
        using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 48 });
        Check(doc.RootElement, "$");
        return JsonNode.Parse(doc.RootElement.GetRawText()) ?? throw new JsonException("root null");
    }
    public static void Check(JsonElement e, string path)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in e.EnumerateObject())
                {
                    if (!names.Add(p.Name)) throw new JsonException($"duplicate property {path}.{p.Name}");
                    Check(p.Value, path + "." + p.Name);
                }
                break;
            case JsonValueKind.Array:
                int i = 0;
                foreach (var item in e.EnumerateArray()) Check(item, $"{path}[{i++}]");
                break;
            case JsonValueKind.Number:
                if (!e.TryGetInt64(out long n) || n < -SafeInteger || n > SafeInteger ||
                    e.GetRawText() != n.ToString(CultureInfo.InvariantCulture))
                    throw new JsonException($"noncanonical or unsafe JSON integer at {path}; use typed decimal strings");
                break;
        }
    }
    public static JsonNode Node<T>(T value) => JsonSerializer.SerializeToNode(value, Options)
        ?? throw new JsonException("null object");
    public static T Read<T>(JsonNode node) => node.Deserialize<T>(Options)
        ?? throw new JsonException($"null {typeof(T).Name}");
    public static T Read<T>(byte[] bytes) => Read<T>(Parse(bytes));

    // Versioned SD2 experimental canonical form (NOT RFC 8785).
    public static byte[] Canonical(JsonNode node)
    {
        using var doc = JsonDocument.Parse(node.ToJsonString(), new JsonDocumentOptions { MaxDepth = 48 });
        Check(doc.RootElement, "$");
        using var mem = new MemoryStream();
        using (var w = new Utf8JsonWriter(mem)) Write(w, doc.RootElement);
        return mem.ToArray();
    }
    private static void Write(Utf8JsonWriter w, JsonElement e)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                w.WriteStartObject();
                foreach (var p in e.EnumerateObject().OrderBy(x => x.Name, StringComparer.Ordinal))
                { w.WritePropertyName(p.Name); Write(w, p.Value); }
                w.WriteEndObject(); break;
            case JsonValueKind.Array:
                w.WriteStartArray(); foreach (var x in e.EnumerateArray()) Write(w, x); w.WriteEndArray(); break;
            default: e.WriteTo(w); break;
        }
    }
    public static string Hash(JsonNode node) => Convert.ToHexString(SHA256.HashData(Canonical(node)));
    public static string Pretty(JsonNode n) => n.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    private sealed class LongString : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
        {
            if (r.TokenType != JsonTokenType.String) throw new JsonException("int64 must be a string");
            string? s = r.GetString();
            if (!long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v) ||
                v.ToString(CultureInfo.InvariantCulture) != s) throw new JsonException("invalid int64 string");
            return v;
        }
        public override void Write(Utf8JsonWriter w, long v, JsonSerializerOptions o) =>
            w.WriteStringValue(v.ToString(CultureInfo.InvariantCulture));
    }
    private sealed class ULongString : JsonConverter<ulong>
    {
        public override ulong Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
        {
            if (r.TokenType != JsonTokenType.String) throw new JsonException("uint64 must be a string");
            string? s = r.GetString();
            if (!ulong.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out ulong v) ||
                v.ToString(CultureInfo.InvariantCulture) != s) throw new JsonException("invalid uint64 string");
            return v;
        }
        public override void Write(Utf8JsonWriter w, ulong v, JsonSerializerOptions o) =>
            w.WriteStringValue(v.ToString(CultureInfo.InvariantCulture));
    }
    private sealed class FixedString : JsonConverter<Fixed6>
    {
        public override Fixed6 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) =>
            r.TokenType == JsonTokenType.String ? Fixed6.Parse(r.GetString()!) :
                throw new JsonException("fixed point must be a decimal string");
        public override void Write(Utf8JsonWriter w, Fixed6 v, JsonSerializerOptions o) => w.WriteStringValue(v.ToString());
    }
}
