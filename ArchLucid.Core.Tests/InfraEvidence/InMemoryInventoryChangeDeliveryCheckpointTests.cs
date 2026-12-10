using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

using Xunit;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InMemoryInventoryChangeDeliveryCheckpointTests
{
    private static readonly InventoryChangeDeliveryStreamKey TestStream =
        InventoryChangeDeliveryStreamKey.FromScope(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), "sub");

    [Fact]
    public async Task Restart_replay_assurance_matches_python_checkpoint_script()
    {
        InMemoryInventoryChangeDeliveryCheckpoint checkpoint = new();
        InventoryChangeDeliveryObservation first = Obs(1, "obs-1", new { observed = 1 });
        InventoryChangeDeliveryObservation second = Obs(2, "obs-2", new { observed = 2 });
        InventoryChangeDeliveryObservation third = Obs(3, "obs-3", new { observed = 3 });

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [first]), 0, 1, ["obs-1"]);

        InventoryChangeDeliveryCheckpointRejectedException conflict = await Assert.ThrowsAsync<
            InventoryChangeDeliveryCheckpointRejectedException>(() =>
                checkpoint.ApplyAsync(TestStream, [Obs(1, "obs-1", new { observed = "other" })]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.IdentityConflict, conflict.Reason);

        InventoryChangeDeliveryCheckpointRejectedException gap = await Assert.ThrowsAsync<
            InventoryChangeDeliveryCheckpointRejectedException>(() => checkpoint.ApplyAsync(TestStream, [third]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.SequenceGap, gap.Reason);

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [first, second]), 1, 2, ["obs-2"]);

        InventoryChangeDeliveryObservation fourthGap = Obs(5, "obs-5", new { observed = 5 });
        await Assert.ThrowsAsync<InventoryChangeDeliveryCheckpointRejectedException>(() =>
            checkpoint.ApplyAsync(TestStream, [third, fourthGap]));

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [third]), 2, 3, ["obs-3"]);

        Assert.Equal(
            ["obs-1", "obs-2", "obs-3"],
            checkpoint.AppliedRows(TestStream).Select(static row => row.ObservationId).ToArray());
    }

    private static InventoryChangeDeliveryObservation Obs(int ordinal, string id, object change) =>
        new(ordinal, id, JsonSerializer.SerializeToElement(change));

    private static void AssertApplyResult(
        InventoryChangeDeliveryCheckpointApplyResult actual,
        int previous,
        int checkpoint,
        string[] applied)
    {
        Assert.Equal(previous, actual.PreviousCheckpoint);
        Assert.Equal(checkpoint, actual.Checkpoint);
        Assert.Equal(applied, actual.AppliedObservationIds);
    }
}