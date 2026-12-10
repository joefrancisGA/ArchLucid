using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

using Xunit;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InventoryChangeDeliveryCheckpointApplicatorTests
{
    [Fact]
    public void Apply_rejects_conflicting_replay_and_sequence_gap()
    {
        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> durable =
        [
            new(1, "obs-1", """{"observed":1}"""),
        ];

        InventoryChangeDeliveryObservation conflict = Obs(1, "obs-1", new { observed = "other" });
        InventoryChangeDeliveryCheckpointRejectedException conflictError =
            Assert.Throws<InventoryChangeDeliveryCheckpointRejectedException>(() =>
                InventoryChangeDeliveryCheckpointApplicator.Apply(durable, [conflict]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.IdentityConflict, conflictError.Reason);

        InventoryChangeDeliveryObservation gap = Obs(3, "obs-3", new { observed = 3 });
        InventoryChangeDeliveryCheckpointRejectedException gapError =
            Assert.Throws<InventoryChangeDeliveryCheckpointRejectedException>(() =>
                InventoryChangeDeliveryCheckpointApplicator.Apply(durable, [gap]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.SequenceGap, gapError.Reason);
    }

    private static InventoryChangeDeliveryObservation Obs(int ordinal, string id, object change) =>
        new(ordinal, id, JsonSerializer.SerializeToElement(change));
}