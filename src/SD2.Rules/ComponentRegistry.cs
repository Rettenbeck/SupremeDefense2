// SPDX-License-Identifier: Apache-2.0
using System.Collections.Frozen;
using System.Text.Json.Nodes;
using SD2.Core.Numerics;
using static SD2.Rules.RulesFields;
using static SD2.Rules.StrictJson;

namespace SD2.Rules;

// Closed built-in registration for the actually supported Foundation
// components. No user type names, reflection activation, mod DLLs or API
// registration yet. Each codec owns its typed decode and normalized encode.
internal static class ComponentRegistry
{
    internal sealed class Builder
    {
        internal DefinitionKind? Kind;
        internal Vec2? Position, Velocity;
        internal ResourceAmounts? Wallet;
        internal DeployAbility? Deploy;
    }
    private sealed record Codec(Action<Builder, JsonObject, string> Decode, Func<EntityDefinition, JsonObject?> Encode);

    private static readonly FrozenDictionary<string, DefinitionKind> Kinds =
        new Dictionary<string, DefinitionKind>(StringComparer.Ordinal)
        {
            ["generic"] = DefinitionKind.Generic, ["player"] = DefinitionKind.Player,
            ["team"] = DefinitionKind.Team, ["tower"] = DefinitionKind.Tower,
            ["weapon"] = DefinitionKind.Weapon, ["projectile"] = DefinitionKind.Projectile,
            ["marker"] = DefinitionKind.Marker
        }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, ActionPermission> Permissions =
        new Dictionary<string, ActionPermission>(StringComparer.Ordinal)
        {
            ["owner"] = ActionPermission.Owner, ["team"] = ActionPermission.Team,
            ["enemy"] = ActionPermission.Enemy, ["anyPlayer"] = ActionPermission.AnyPlayer
        }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, Codec> Codecs =
        new Dictionary<string, Codec>(StringComparer.Ordinal)
        {
            ["core:kind"] = new(
                (b, o, p) =>
                {
                    Exact(o, p, "value");
                    if (!Kinds.TryGetValue(Text(o["value"], Pointer(p, "value")), out var kind))
                        throw Fail(RulesError.InvalidValue, Pointer(p, "value"), "Unknown Foundation role.");
                    b.Kind = kind;
                },
                d => new JsonObject { ["value"] = Kinds.Single(k => k.Value == d.Kind).Key }),
            ["core:position"] = new(
                (b, o, p) =>
                {
                    Exact(o, p, "x", "y");
                    b.Position = new(Fixed(o["x"], Pointer(p, "x")), Fixed(o["y"], Pointer(p, "y")));
                },
                d => d.InitialPosition is { } pos ? Vector(pos, "x", "y") : null),
            ["core:motion"] = new(
                (b, o, p) =>
                {
                    Exact(o, p, "velocityX", "velocityY");
                    b.Velocity = new(Fixed(o["velocityX"], Pointer(p, "velocityX")),
                        Fixed(o["velocityY"], Pointer(p, "velocityY")));
                },
                d => d.VelocityPerSecond is { } v ? Vector(v, "velocityX", "velocityY") : null),
            ["core:wallet"] = new(
                (b, o, p) =>
                {
                    Exact(o, p, "balances");
                    string bp = Pointer(p, "balances");
                    b.Wallet = ReadAmounts(Object(o["balances"], bp), bp, positive: false);
                },
                d => d.InitialWallet is { } wallet ? new JsonObject { ["balances"] = WriteAmounts(wallet) } : null),
            ["core:deploy"] = new(
                (b, o, p) =>
                {
                    Exact(o, p, "definition", "permission", "costs");
                    if (!Permissions.TryGetValue(Text(o["permission"], Pointer(p, "permission")), out var permission))
                        throw Fail(RulesError.InvalidValue, Pointer(p, "permission"), "Unknown action permission.");
                    string cp = Pointer(p, "costs");
                    b.Deploy = new(Id(Text(o["definition"], Pointer(p, "definition")), Pointer(p, "definition")),
                        permission, ReadAmounts(Object(o["costs"], cp), cp, positive: true));
                },
                d => d.Deploy is { } deploy ? new JsonObject
                {
                    ["definition"] = deploy.Definition.ToString(),
                    ["permission"] = Permissions.Single(x => x.Value == deploy.Permission).Key,
                    ["costs"] = WriteAmounts(deploy.Costs)
                } : null)
        }.ToFrozenDictionary(StringComparer.Ordinal);

    private static ResourceAmounts ReadAmounts(JsonObject obj, string path, bool positive)
    {
        if (obj.Count > ResourceAmounts.MaxAccounts)
            throw Fail(RulesError.LimitExceeded, path, "Too many resource accounts.");
        var rows = new List<ResourceAmount>();
        foreach (var (key, node) in obj.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            string p = Pointer(path, key);
            var id = Id(key, p);
            var amount = Fixed(node, p);
            if (amount < Fixed6.Zero || (positive && amount == Fixed6.Zero))
                throw Fail(RulesError.InvalidValue, p, "Balances must be nonnegative; cost entries must be positive.");
            rows.Add(new(id, amount));
        }
        return new(rows);
    }

    private static JsonObject WriteAmounts(ResourceAmounts amounts)
    {
        var obj = new JsonObject();
        foreach (var row in amounts.Items) obj.Add(row.Resource.ToString(), row.Amount.ToString());
        return obj;
    }

    private static JsonObject Vector(Vec2 v, string x, string y) => new()
    {
        [x] = v.X.ToString(), [y] = v.Y.ToString()
    };

    internal static Builder Decode(JsonObject components, string path)
    {
        var builder = new Builder();
        foreach (var (key, value) in components.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            string p = Pointer(path, key);
            if (!Codecs.TryGetValue(key, out var codec))
                throw Fail(RulesError.UnknownComponent, p, "Component codec is not registered.");
            codec.Decode(builder, Object(value, p), p);
        }
        if (builder.Kind is null)
            throw Fail(RulesError.MissingField, Pointer(path, "core:kind"), "Foundation role is required.");
        if (builder.Velocity is not null && builder.Position is null)
            throw Fail(RulesError.InvalidValue, Pointer(path, "core:motion"), "Motion requires position.");
        if (builder.Wallet is not null && builder.Kind != DefinitionKind.Player)
            throw Fail(RulesError.InvalidValue, Pointer(path, "core:wallet"), "Only players have fixture wallets.");
        if (builder.Deploy is not null && builder.Position is null)
            throw Fail(RulesError.InvalidValue, Pointer(path, "core:deploy"), "Deploy requires position.");
        return builder;
    }

    internal static JsonObject Encode(EntityDefinition definition)
    {
        var result = new JsonObject();
        foreach (var (id, codec) in Codecs.OrderBy(k => k.Key, StringComparer.Ordinal))
            if (codec.Encode(definition) is { } component) result.Add(id, component);
        return result;
    }
}
