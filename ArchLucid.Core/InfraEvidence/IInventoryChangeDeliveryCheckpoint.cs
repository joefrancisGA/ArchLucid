namespace ArchLucid.Core.InfraEvidence;

/// <summary>
///     Durable consumer checkpoint for a single inventory-change observation stream.
///     Delivery records identity and payload only; it does not establish effective inventory state.
/// </summary>
public interface IInventoryChangeDeliveryCheckpoint
{
    Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default);
}