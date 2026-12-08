using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryChangeDeliveryObservationFactoryTests
{
    [Fact]
    public void ForMaterializedCapture_binds_snapshot_identity_and_content_hash()
    {
        Guid snapshotId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        byte[] hash = Convert.FromHexString("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef");

        InventoryChangeDeliveryCheckpointWrite write =
            InventoryChangeDeliveryObservationFactory.ForMaterializedCapture(
                snapshotId, hash, AzureInventoryCaptureStatus.Succeeded, "sub-id", 3);

        Assert.Equal(snapshotId.ToString("D"), write.ObservationId);

        JsonElement payload = write.Change;
        Assert.Equal("inventory.capture.materialized", payload.GetProperty("kind").GetString());
        Assert.Equal(snapshotId.ToString("D"), payload.GetProperty("snapshotId").GetString());
        Assert.Equal(Convert.ToBase64String(hash), payload.GetProperty("contentHashSha256").GetString());
        Assert.Equal(3, payload.GetProperty("resourceCount").GetInt32());
    }
}