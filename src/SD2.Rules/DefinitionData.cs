// SPDX-License-Identifier: Apache-2.0
using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;
using SD2.Core.Numerics;

namespace SD2.Rules;

/// <summary>Stable data identifier, not a match-local EntityId or CLR type name.
/// Default denotes no definition in legacy diagnostics.</summary>
public readonly record struct DefinitionId
{
    private readonly string? value;
    private DefinitionId(string text) => value = text;
    public bool IsNone => value is null;
    public override string ToString() => value ?? "";

    public static DefinitionId Parse(string text) => TryParse(text, out var id)
        ? id : throw new FormatException("Expected a lowercase namespaced definition ID.");

    public static bool TryParse(string? text, out DefinitionId id)
    {
        id = default;
        if (text is null || text.Length > 96) return false;
        int colon = text.IndexOf(':');
        if (colon <= 0 || colon == text.Length - 1) return false;
        static bool Segment(ReadOnlySpan<char> s)
        {
            if (s[0] is < 'a' or > 'z') return false;
            foreach (char c in s)
                if (c is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-' or '.')) return false;
            return true;
        }
        if (!Segment(text.AsSpan(0, colon)) || !Segment(text.AsSpan(colon + 1))) return false;
        id = new(text);
        return true;
    }
}

// Role is the minimal existing Foundation identity discriminator, not a
// final gameplay classification or a CLR polymorphic deserialization key.
public enum DefinitionKind { Generic, Player, Team, Tower, Weapon, Projectile, Marker }

public sealed class EntityDefinition
{
    internal EntityDefinition(DefinitionId id, DefinitionKind kind, Vec2? initialPosition,
        Vec2? velocityPerSecond, DefinitionId[] children, ResourceAmounts? wallet, DeployAbility? deploy)
    {
        Id = id;
        Kind = kind;
        InitialPosition = initialPosition;
        VelocityPerSecond = velocityPerSecond;
        Children = Array.AsReadOnly(children);
        InitialWallet = wallet;
        Deploy = deploy;
    }

    public DefinitionId Id { get; }
    public DefinitionKind Kind { get; }
    public Vec2? InitialPosition { get; }
    public Vec2? VelocityPerSecond { get; }
    public ResourceAmounts? InitialWallet { get; }
    public DeployAbility? Deploy { get; }
    // Ordered child occurrences; repetition is meaningful.
    public IReadOnlyList<DefinitionId> Children { get; }
}

/// <summary>Validated immutable effective rules. JSON and typed definitions
/// agree by construction; no mutable JsonNode or dictionary escapes.</summary>
public sealed class RulesPackage
{
    private readonly FrozenDictionary<DefinitionId, EntityDefinition> entities;
    private readonly string prettyJson;

    internal RulesPackage(DefinitionId id, IEnumerable<EntityDefinition> definitions, string canonicalJson, string prettyJson)
    {
        Id = id;
        var ordered = definitions.OrderBy(d => d.Id.ToString(), StringComparer.Ordinal).ToArray();
        Definitions = Array.AsReadOnly(ordered);
        entities = ordered.ToFrozenDictionary(d => d.Id);
        CanonicalJson = canonicalJson;
        this.prettyJson = prettyJson;
        RulesHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson)));
    }

    public const int SchemaVersion = 1;
    public DefinitionId Id { get; }
    public IReadOnlyList<EntityDefinition> Definitions { get; }
    public string CanonicalJson { get; }
    public string RulesHash { get; }
    public string ExportJson() => prettyJson;

    public bool TryGet(DefinitionId id, out EntityDefinition? definition) => entities.TryGetValue(id, out definition);
    public EntityDefinition Get(DefinitionId id) => entities.TryGetValue(id, out var definition)
        ? definition : throw new KeyNotFoundException("Unknown definition: " + id);
}
