using System.Text.Json;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Durable checkpoint payload without a pre-assigned stream ordinal (allocated in SQL).</summary>
public sealed record InventoryChangeDeliveryCheckpointWrite(string ObservationId, JsonElement Change);