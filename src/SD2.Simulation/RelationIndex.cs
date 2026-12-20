// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;

namespace SD2.Simulation;

// Derived reverse index. Always reconstructible from the authoritative components.
internal sealed class RelationIndex
{
    private readonly Dictionary<EntityId, SortedSet<EntityId>> sources = [];

    public void Add(EntityId target, EntityId source)
    {
        if (target.IsNone) return;
        if (!sources.TryGetValue(target, out var set))
            sources.Add(target, set = []);
        if (!set.Add(source)) throw new InvalidOperationException("Duplicate reverse relation.");
    }

    public void Remove(EntityId target, EntityId source)
    {
        if (target.IsNone) return;
        if (!sources.TryGetValue(target, out var set) || !set.Remove(source))
            throw new InvalidOperationException("Missing reverse relation.");
        if (set.Count == 0) sources.Remove(target);
    }

    public void Replace(EntityId oldTarget, EntityId newTarget, EntityId source)
    {
        if (oldTarget == newTarget) return;
        Remove(oldTarget, source);
        Add(newTarget, source);
    }

    public EntityId[] Sources(EntityId target) =>
        sources.TryGetValue(target, out var set) ? [.. set] : [];

    public bool SameAs(RelationIndex other) =>
        sources.Count == other.sources.Count &&
        sources.All(pair => other.sources.TryGetValue(pair.Key, out var set) && set.SetEquals(pair.Value));

    public void Clear() => sources.Clear();
}
