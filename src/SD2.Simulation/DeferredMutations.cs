// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;

namespace SD2.Simulation;

public enum MutationKind { Spawn, Destroy }

public readonly record struct MutationReceipt(
    EntityId Source, int Sequence, MutationKind Kind, WorldError Error, EntityId Entity)
{
    public bool Succeeded => Error == WorldError.None;
}

internal readonly record struct MutationIntent(
    EntityId Source, int Sequence, MutationKind Kind, EntitySpec Spec, EntityId Target);

// A callback-scoped writer; storing this reference does not permit later writes.
// IDs for spawns are assigned only at the barrier, not during query traversal.
public sealed class DeferredMutations
{
    private readonly List<MutationIntent> intents;
    private readonly EntityId source;
    private int sequence;
    private bool open = true;

    internal DeferredMutations(List<MutationIntent> intents, EntityId source)
    {
        this.intents = intents;
        this.source = source;
    }

    public void Spawn(EntitySpec spec = default) => Add(MutationKind.Spawn, spec, EntityId.None);
    public void Destroy(EntityId target) => Add(MutationKind.Destroy, default, target);
    private void Add(MutationKind kind, EntitySpec spec, EntityId target)
    {
        if (!open) throw new InvalidOperationException("The query writer has expired.");
        intents.Add(new(source, sequence++, kind, spec, target));
    }
    internal void Close() => open = false;
}
