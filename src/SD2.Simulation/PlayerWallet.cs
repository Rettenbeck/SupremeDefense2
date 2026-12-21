// SPDX-License-Identifier: Apache-2.0
using Arch.Core;
using SD2.Core.Identity;
using SD2.Rules;

namespace SD2.Simulation;

// Resource vector is immutable; only replacing the whole ECS component
// changes the authoritative wallet. Detached frames may safely share vectors.
internal readonly record struct WalletComponent(ResourceAmounts Balances);
public readonly record struct PlayerWallet(EntityId Player, ResourceAmounts Balances);

public sealed partial class SimulationWorld
{
    private readonly QueryDescription wallets = new QueryDescription().WithAll<IdentityComponent, WalletComponent>();

    internal ResourceAmounts? GetWallet(EntityId player)
    {
        EnsureReadable();
        return Optional<WalletComponent>(Require(player))?.Balances;
    }

    internal void SetWallet(EntityId player, ResourceAmounts balances)
    {
        EnsureWritable();
        var entity = Require(player);
        if (world.Get<IdentityComponent>(entity).Kind != EntityKind.Player)
            throw new InvalidOperationException("Only a Player can have a wallet.");
        SetOptional<WalletComponent>(entity, new(balances));
    }

    internal PlayerWallet[] SnapshotWallets()
    {
        EnsureReadable();
        var rows = new List<PlayerWallet>();
        world.Query(in wallets, (ref IdentityComponent id, ref WalletComponent wallet) =>
            rows.Add(new(id.Id, wallet.Balances)));
        return rows.OrderBy(x => x.Player).ToArray();
    }
}
