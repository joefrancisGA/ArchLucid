using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

internal static class InventoryChangeDeliveryObservationFactory
{
    public static InventoryChangeDeliveryCheckpointWrite ForMaterializedCapture(
        Guid snapshotId,
        byte[] contentHashSha256,
        AzureInventoryCaptureStatus captureStatus,
        string? subscriptionId,
        int resourceCount)
    {
        ArgumentNullException.ThrowIfNull(contentHashSha256);

        JsonElement change = JsonSerializer.SerializeToElement(
            new
            {
                kind = "inventory.capture.materialized",
                snapshotId = snapshotId.ToString("D"),
                contentHashSha256 = Convert.ToBase64String(contentHashSha256),
                captureStatus = captureStatus.ToString(),
                subscriptionId,
                resourceCount,
            });

        return new InventoryChangeDeliveryCheckpointWrite(snapshotId.ToString("D"), change);
    }
}