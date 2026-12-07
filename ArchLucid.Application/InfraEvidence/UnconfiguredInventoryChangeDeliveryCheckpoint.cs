using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>
/// Default <see cref="IInventoryChangeDeliveryCheckpoint"/> registration when no durable store is wired.
/// Always rejects <see cref="ApplyAsync"/> so callers cannot treat an unconfigured port as a successful no-op.
/// </summary>
public sealed class UnconfiguredInventoryChangeDeliveryCheckpoint(
    IOptions<InventoryChangeDeliveryCheckpointOptions> options)
    : IInventoryChangeDeliveryCheckpoint
{
    public Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        if (options.Value.Enabled)
        {
            throw new InvalidOperationException(
                "Inventory change delivery checkpoint is enabled but no durable store is registered.");
        }

        throw new InvalidOperationException(
            "Inventory change delivery checkpoint is unconfigured (ArchLucid:InfraEvidence:InventoryChangeDeliveryCheckpoint:Enabled=false).");
    }
}
