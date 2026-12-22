// SPDX-License-Identifier: Apache-2.0
using System.Text.Json;
using System.Text.Json.Nodes;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;
using SD2.Simulation;
using static SD2.Persistence.SnapshotJson;

namespace SD2.Persistence;

// Stable wire IDs, explicit codecs, no CLR type names or reflective activation.
internal static class SnapshotComponentRegistry
{
    private static readonly string[] Kinds = ["generic","player","team","tower","weapon","projectile","marker"];
    private static JsonObject V(params (string Key, JsonNode? Value)[] fields)
    {
        var o = new JsonObject { ["version"] = 1 };
        foreach (var (key,value) in fields) o.Add(key,value);
        return o;
    }
    private static string Id(EntityId id) => S(id.Value);
    internal static JsonObject Encode(EntityState row, ResourceAmounts? wallet)
    {
        var s = row.Spec;
        var c = new JsonObject();
        if (s.Attribution is { } a) c.Add("sd2.attribution",V(("source",Id(a.Source)),("owner",Id(a.Owner)),("team",Id(a.Team))));
        if (!s.Definition.IsNone) c.Add("sd2.definition",V(("id",s.Definition.ToString())));
        c.Add("sd2.kind",V(("value",Kinds[(int)s.Kind])));
        if (s.Motion is { } m) c.Add("sd2.motion",V(("velocityX",m.VelocityPerSecond.X.ToString()),("velocityY",m.VelocityPerSecond.Y.ToString()),("remainderX",m.RemainderX),("remainderY",m.RemainderY),("emitEcho",m.EmitEcho)));
        if (s.Ownership != Ownership.Neutral) c.Add("sd2.ownership",V(("owner",Id(s.Ownership.Owner)),("inheritsParent",s.Ownership.InheritsParent)));
        if (!s.Parent.IsNone) c.Add("sd2.parent",V(("parent",Id(s.Parent))));
        if (s.Position is { } p) c.Add("sd2.position",V(("x",p.X.ToString()),("y",p.Y.ToString())));
        if (!s.Target.IsNone) c.Add("sd2.target",V(("target",Id(s.Target))));
        if (!s.Team.IsNone) c.Add("sd2.team",V(("team",Id(s.Team))));
        if (wallet is not null)
        {
            var balances = new JsonObject();
            foreach (var item in wallet.Items) balances.Add(item.Resource.ToString(),item.Amount.ToString());
            c.Add("sd2.wallet",V(("balances",balances)));
        }
        return new JsonObject { ["id"]=Id(row.Id), ["components"]=c };
    }

    internal static (EntityState Row, ResourceAmounts? Wallet) Decode(JsonElement e,string p)
    {
        Exact(e,p,"id","components");
        var id=Entity(e.GetProperty("id"),P(p,"id"));
        var c=e.GetProperty("components"); p=P(p,"components"); Object(c,p);
        EntitySpec s=default;
        ResourceAmounts? wallet=null;
        if(!c.TryGetProperty("sd2.kind",out _))throw Fail(SnapshotError.InvalidShape,p,"Missing sd2.kind.");
        foreach(var field in c.EnumerateObject())
        {
            var v=field.Value; var q=P(p,field.Name);
            void Shape(params string[] names)
            {
                Exact(v,q,["version",..names]);
                if(Int(v.GetProperty("version"),P(q,"version"))!=1)
                    throw Fail(SnapshotError.UnsupportedFormat,P(q,"version"),"Unsupported component version.");
            }
            EntityId Ref(string name, bool optional=false)
            {
                var value=Entity(v.GetProperty(name),P(q,name));
                if(!optional&&value.IsNone)throw Fail(SnapshotError.InvalidValue,P(q,name),"Absent reference must be omitted.");
                return value;
            }
            Fixed6 F(string name)=>Fixed(v.GetProperty(name),P(q,name));
            int I(string name)=>Int(v.GetProperty(name),P(q,name));
            bool B(string name)=>Bool(v.GetProperty(name),P(q,name));
            switch(field.Name)
            {
                case "sd2.kind":
                    Shape("value");
                    int k=System.Array.IndexOf(Kinds,Text(v.GetProperty("value"),P(q,"value")));
                    if(k<0)throw Fail(SnapshotError.InvalidValue,q,"Unknown entity kind.");
                    s=s with {Kind=(EntityKind)k};break;
                case "sd2.definition":Shape("id");s=s with {Definition=Definition(v.GetProperty("id"),P(q,"id"))};break;
                case "sd2.attribution":Shape("source","owner","team");s=s with {Attribution=new(Ref("source"),Ref("owner",true),Ref("team",true))};break;
                case "sd2.motion":Shape("velocityX","velocityY","remainderX","remainderY","emitEcho");
                    s=s with {Motion=new(new(F("velocityX"),F("velocityY")),I("remainderX"),I("remainderY"),B("emitEcho"))};break;
                case "sd2.ownership":
                    Shape("owner","inheritsParent");var owner=new Ownership(Ref("owner",true),B("inheritsParent"));
                    if(owner==Ownership.Neutral)throw Fail(SnapshotError.InvalidValue,q,"Neutral ownership must be omitted.");
                    s=s with {Ownership=owner};break;
                case "sd2.parent":Shape("parent");s=s with {Parent=Ref("parent")};break;
                case "sd2.position":Shape("x","y");s=s with {Position=new(F("x"),F("y"))};break;
                case "sd2.target":Shape("target");s=s with {Target=Ref("target")};break;
                case "sd2.team":Shape("team");s=s with {Team=Ref("team")};break;
                case "sd2.wallet":
                    Shape("balances");var b=v.GetProperty("balances");var bp=P(q,"balances");Object(b,bp);
                    var items=new List<ResourceAmount>();
                    foreach(var item in b.EnumerateObject())
                    {
                        if(items.Count>=ResourceAmounts.MaxAccounts)throw Fail(SnapshotError.LimitExceeded,bp,"Too many wallet accounts.");
                        if(!DefinitionId.TryParse(item.Name,out var resource))throw Fail(SnapshotError.InvalidValue,bp,"Invalid resource ID.");
                        var amount=Fixed(item.Value,P(bp,item.Name));
                        if(amount<Fixed6.Zero)throw Fail(SnapshotError.InvalidValue,bp,"Negative balance.");
                        items.Add(new(resource,amount));
                    }
                    wallet=new(items);break;
                default:throw Fail(SnapshotError.UnknownComponent,q,"Unknown authoritative component.");
            }
        }
        return (new(id,s),wallet);
    }
}
