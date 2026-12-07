using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>No-op checkpoint when <see cref="InventoryChangeDeliveryCheckpointOptions.Enabled"/> is false.</summary>
public sealed class NullInventoryChangeDeliveryCheckpoint(IOptions<InventoryChangeDeliveryCheckpointOptions> options)
    : IInventoryChangeDeliveryCheckpoint
{
    public Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        if (options.Value.Enabled)
        {
            throw new InvalidOperationException(
                "Inventory change delivery checkpoint is enabled but no durable store is registered.");
        }

        throw new InvalidOperationException(
            "Inventory change delivery checkpoint is disabled (ArchLucid:InfraEvidence:InventoryChangeDeliveryCheckpoint:Enabled=false).");
    }
}