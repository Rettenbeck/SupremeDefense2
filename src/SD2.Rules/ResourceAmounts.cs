// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Numerics;

namespace SD2.Rules;

public readonly record struct ResourceAmount(DefinitionId Resource, Fixed6 Amount);

/// <summary>Immutable sorted nonnegative resource vector. An absent account is
/// distinct from an explicitly present zero account. IDs are namespaced; a full
/// resource-definition registry and flows are not introduced by this fixture.</summary>
public sealed class ResourceAmounts
{
    public const int MaxAccounts = 64;
    public ResourceAmounts(IEnumerable<ResourceAmount> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var rows = items.Take(MaxAccounts + 1).OrderBy(x => x.Resource.ToString(), StringComparer.Ordinal).ToArray();
        if (rows.Length > MaxAccounts || rows.Any(x => x.Resource.IsNone || x.Amount < Fixed6.Zero) ||
            rows.Select(x => x.Resource).Distinct().Count() != rows.Length)
            throw new ArgumentException("Expected unique nonnegative resource accounts within the limit.", nameof(items));
        Items = Array.AsReadOnly(rows);
    }
    public IReadOnlyList<ResourceAmount> Items { get; }
    public bool TryGet(DefinitionId id, out Fixed6 value)
    {
        foreach (var item in Items)
            if (item.Resource == id) { value = item.Amount; return true; }
        value = default;
        return false;
    }
}

public enum ActionPermission { Owner, Team, Enemy, AnyPlayer }

/// <summary>One concrete data-driven action for 02.2, not a generic scripting API.
/// The actor pays all costs; the source may be owned by someone else.</summary>
public sealed record DeployAbility(DefinitionId Definition, ActionPermission Permission, ResourceAmounts Costs);
