// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using System.Text.Json;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;

namespace SD2.Persistence;

/// <summary>Strict, bounded parser; JsonDocument preserves duplicate property
/// occurrences until our recursive check (including escaped names).</summary>
internal static class SnapshotJson
{
    private static readonly UTF8Encoding Utf8 = new(false,true);
    internal static SnapshotException Fail(SnapshotError error,string path,string details) => new(error,path,details);
    internal static string P(string path,string key) => path+"/"+key.Replace("~","~0",StringComparison.Ordinal).Replace("/","~1",StringComparison.Ordinal);
    internal static JsonDocument Parse(ReadOnlyMemory<byte> data)
    {
        if(data.Length>SnapshotCodec.MaxDocumentBytes)throw Fail(SnapshotError.LimitExceeded,"","Snapshot too large.");
        if(data.Span.StartsWith(new byte[]{0xef,0xbb,0xbf}))data=data[3..];
        JsonDocument? doc=null;
        try
        {
            _=Utf8.GetCharCount(data.Span);
            doc=JsonDocument.Parse(data,new JsonDocumentOptions{MaxDepth=SnapshotCodec.MaxJsonDepth});
            Validate(doc.RootElement,"");
            return doc;
        }
        catch(SnapshotException){doc?.Dispose();throw;}
        catch(Exception ex) when(ex is JsonException or DecoderFallbackException or InvalidOperationException)
        {doc?.Dispose();throw Fail(SnapshotError.InvalidJson,"","Malformed JSON, UTF-8, or excessive nesting.");}
    }
    private static void Validate(JsonElement e,string p)
    {
        switch(e.ValueKind)
        {
            case JsonValueKind.Object:
                var names=new HashSet<string>(StringComparer.Ordinal);
                foreach(var field in e.EnumerateObject())
                {
                    string path=P(p,field.Name);
                    if(!names.Add(field.Name))throw Fail(SnapshotError.DuplicateKey,path,"Duplicate property.");
                    Validate(field.Value,path);
                }
                break;
            case JsonValueKind.Array:
                int i=0;
                foreach(var item in e.EnumerateArray())Validate(item,P(p,(i++).ToString(CultureInfo.InvariantCulture)));
                break;
            case JsonValueKind.Number:
                if(!e.TryGetInt64(out long n)||n is <-9007199254740991L or >9007199254740991L||
                    e.GetRawText()!=n.ToString(CultureInfo.InvariantCulture))
                    throw Fail(SnapshotError.InvalidValue,p,"Expected canonical safe integer token; 64-bit values are strings.");
                break;
            case JsonValueKind.String: _=e.GetString();break;
        }
    }
    internal static void Object(JsonElement e,string p)
    {
        if(e.ValueKind!=JsonValueKind.Object)throw Fail(SnapshotError.InvalidShape,p,"Expected object.");
    }
    internal static void Exact(JsonElement e,string p,params string[] fields)
    {
        Object(e,p);
        foreach(var f in e.EnumerateObject())
            if(!fields.Contains(f.Name,StringComparer.Ordinal))throw Fail(SnapshotError.UnknownField,P(p,f.Name),"Unknown field.");
        foreach(var f in fields)
            if(!e.TryGetProperty(f,out _))throw Fail(SnapshotError.InvalidShape,P(p,f),"Required field missing.");
    }
    internal static void Array(JsonElement e,string p,int max)
    {
        if(e.ValueKind!=JsonValueKind.Array)throw Fail(SnapshotError.InvalidShape,p,"Expected array.");
        if(e.GetArrayLength()>max)throw Fail(SnapshotError.LimitExceeded,p,"Too many items.");
    }
    internal static string Text(JsonElement e,string p)
        => e.ValueKind==JsonValueKind.String&&e.GetString() is { } s?s:throw Fail(SnapshotError.InvalidShape,p,"Expected string.");
    internal static int Int(JsonElement e,string p)
        => e.ValueKind==JsonValueKind.Number&&e.TryGetInt32(out int i)?i:throw Fail(SnapshotError.InvalidValue,p,"Expected Int32.");
    internal static bool Bool(JsonElement e,string p)
        => e.ValueKind is JsonValueKind.True or JsonValueKind.False?e.GetBoolean():throw Fail(SnapshotError.InvalidShape,p,"Expected boolean.");
    internal static ulong U64(JsonElement e,string p)
    {
        var s=Text(e,p);
        if(!ulong.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out ulong x)||s!=x.ToString(CultureInfo.InvariantCulture))
            throw Fail(SnapshotError.InvalidValue,p,"Expected canonical UInt64 decimal string.");
        return x;
    }
    internal static EntityId Entity(JsonElement e,string p)=>new(U64(e,p));
    internal static DefinitionId Definition(JsonElement e,string p)
        => DefinitionId.TryParse(Text(e,p),out var id)?id:throw Fail(SnapshotError.InvalidValue,p,"Invalid namespaced ID.");
    internal static Fixed6 Fixed(JsonElement e,string p)
        => Fixed6.TryParse(Text(e,p),out var f)?f:throw Fail(SnapshotError.InvalidValue,p,"Invalid Fixed6 string.");
    internal static string Hash(JsonElement e,string p)
    {
        var s=Text(e,p);
        if(s.Length!=64||s.Any(c=>c is not(>= '0' and <= '9' or >= 'a' and <= 'f')))
            throw Fail(SnapshotError.InvalidValue,p,"Expected lowercase SHA256.");
        return s;
    }
    internal static string S(ulong x)=>x.ToString(CultureInfo.InvariantCulture);
}
