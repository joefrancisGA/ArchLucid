using System.Text.Json;

namespace ArchLucid.Core.InfraEvidence;

public sealed record InventoryChangeDeliveryObservation(int Ordinal, string ObservationId, JsonElement Change);

public sealed record InventoryChangeDeliveryCheckpointApplyResult(
    int PreviousCheckpoint,
    int Checkpoint,
    IReadOnlyList<string> AppliedObservationIds);

public enum InventoryChangeDeliveryCheckpointRejectReason
{
    InvalidObservation,
    IdentityConflict,
    SequenceGap,
}

public sealed class InventoryChangeDeliveryCheckpointRejectedException(
    InventoryChangeDeliveryCheckpointRejectReason reason,
    string message)
    : Exception(message)
{
    public InventoryChangeDeliveryCheckpointRejectReason Reason { get; } = reason;
}