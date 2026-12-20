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
                d => d.VelocityPerSecond is { } v ? Vector(v, "velocityX", "velocityY") : null)
        }.ToFrozenDictionary(StringComparer.Ordinal);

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
