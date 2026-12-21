// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;

namespace SD2.Simulation;

public sealed partial class SimulationMatch
{
    // One concrete validate -> plan -> commit path. Sources are revalidated
    // against the live World after every previous successful command in the batch.
    private CommandReceipt ApplyDefinedDeploy(uint sequence, DeployDefinitionCommand command, HashSet<EntityId> usedSources)
    {
        CommandReceipt Reject(CommandError error) => new(sequence, error, EntityId.None);
        if (!world.TryGet(command.ActingPlayer, out var actor) || actor.Spec.Kind != EntityKind.Player)
            return Reject(CommandError.InvalidActor);
        if (!world.TryGet(command.Source, out var source))
            return Reject(CommandError.MissingSource);
        if (source.Spec.Definition.IsNone || Rules!.Get(source.Spec.Definition).Deploy is not { } ability)
            return Reject(CommandError.MissingAbility);
        if (!Permitted(actor, source, ability.Permission))
            return Reject(CommandError.Unauthorized);
        if (source.Spec.Position is not { } origin) return Reject(CommandError.MissingPosition);
        if (usedSources.Contains(source.Id)) return Reject(CommandError.SourceAlreadyUsed);

        // Plan all costs in a detached vector. A failure on the second account
        // does not change the first; no allocation or RNG mutation occurs.
        ResourceAmounts? after = null;
        if (ability.Costs.Items.Count != 0)
        {
            var wallet = world.GetWallet(actor.Id);
            if (wallet is null) return Reject(CommandError.MissingResourceAccount);
            foreach (var cost in ability.Costs.Items)
            {
                if (!wallet.TryGet(cost.Resource, out var balance)) return Reject(CommandError.MissingResourceAccount);
                if (balance < cost.Amount) return Reject(CommandError.InsufficientResources);
            }
            after = new(wallet.Items.Select(item => ability.Costs.TryGet(item.Resource, out var cost)
                ? item with { Amount = item.Amount - cost } : item));
        }

        Vec2 position;
        try { position = origin + command.Offset; }
        catch (OverflowException) { return Reject(CommandError.PositionOverflow); }

        EntityState[] rows;
        try { rows = DefinitionBootstrap.Plan(Rules!, [new(ability.Definition, position, actor.Id)], world.NextEntityId); }
        catch (OverflowException) { return Reject(CommandError.IdExhausted); }
        // Rules and the bootstrap guarantee all generated parent/ownership roles;
        // check first movement for every generated entity before writing anything.
        try
        {
            foreach (var row in rows)
                if (row.Spec.Motion is { } motion)
                    _ = Movement.Advance(row.Spec.Position!.Value, motion, ticksPerSecond);
        }
        catch (OverflowException) { return Reject(CommandError.PositionOverflow); }

        // All normal rejection paths are complete. Any unexpected ECS failure is
        // fail-stop at the outer Step, not a purported general world rollback.
        foreach (var row in rows)
            if (world.Spawn(row.Spec) != row.Id)
                throw new InvalidOperationException("Planned allocator disagrees with commit.");
        if (after is not null) world.SetWallet(actor.Id, after);
        usedSources.Add(source.Id);
        return new(sequence, CommandError.None, rows[0].Id);
    }

    private bool Permitted(EntityState actor, EntityState source, ActionPermission permission)
    {
        // A Player is its own action principal; explicit ownership remains a
        // separate relation. Other entities use the existing effective owner.
        var owner = source.Spec.Kind == EntityKind.Player ? source.Id : world.EffectiveOwner(source.Id);
        bool own = owner == actor.Id;
        bool sameTeam = !owner.IsNone && !actor.Spec.Team.IsNone &&
            world.Get(owner).Spec.Team == actor.Spec.Team;
        return permission switch
        {
            ActionPermission.Owner => own,
            ActionPermission.Team => own || sameTeam,
            ActionPermission.Enemy => !owner.IsNone && !own && !sameTeam,
            ActionPermission.AnyPlayer => true,
            _ => throw new InvalidOperationException("Unregistered permission.")
        };
    }
}
