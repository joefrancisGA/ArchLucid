using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryChangeDeliveryCheckpointTests
{
    private static readonly InventoryChangeDeliveryStreamKey TestStream =
        InventoryChangeDeliveryStreamKey.FromScope(Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"), "sub");

    [Fact]
    public async Task Restart_replays_exact_observation_without_duplicate_or_lost_next_in_memory()
    {
        await Assert_restart_assurance_scenario_async(new InMemoryInventoryChangeDeliveryCheckpoint(), static checkpoint =>
            ((InMemoryInventoryChangeDeliveryCheckpoint)checkpoint).AppliedRows(TestStream).Select(r => r.ObservationId).ToArray());
    }

    [Fact]
    public async Task Restart_replays_exact_observation_without_duplicate_or_lost_next_on_sqlite()
    {
        string path = Path.Combine(Path.GetTempPath(), "fnd124-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using SqliteInventoryChangeDeliveryCheckpoint checkpoint = new(path);
            await Assert_restart_assurance_scenario_async(checkpoint, c => ((SqliteInventoryChangeDeliveryCheckpoint)c).ListObservationIdsOrdered());
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Exact_duplicate_in_one_batch_replays_without_throwing_in_memory()
    {
        InventoryChangeDeliveryObservation observation = Obs(1, "obs-1", new { observed = 1 });
        await AssertExactDuplicateReplayAsync(new InMemoryInventoryChangeDeliveryCheckpoint(), observation, checkpoint =>
            ((InMemoryInventoryChangeDeliveryCheckpoint)checkpoint).AppliedRows(TestStream).Select(row => row.ObservationId).ToArray());
    }

    [Fact]
    public async Task Exact_duplicate_in_one_batch_replays_without_throwing_on_sqlite()
    {
        string path = Path.Combine(Path.GetTempPath(), "fnd124-dup-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using SqliteInventoryChangeDeliveryCheckpoint checkpoint = new(path);
            InventoryChangeDeliveryObservation observation = Obs(1, "obs-1", new { observed = 1 });
            await AssertExactDuplicateReplayAsync(checkpoint, observation, store =>
                ((SqliteInventoryChangeDeliveryCheckpoint)store).ListObservationIdsOrdered());
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Unconfigured_checkpoint_rejects_apply_when_disabled()
    {
        UnconfiguredInventoryChangeDeliveryCheckpoint checkpoint = new(
            Microsoft.Extensions.Options.Options.Create(new InventoryChangeDeliveryCheckpointOptions()));
        InventoryChangeDeliveryObservation observation = Obs(1, "obs-1", new { observed = 1 });
        InvalidOperationException error =
            await Assert.ThrowsAsync<InvalidOperationException>(() => checkpoint.ApplyAsync(TestStream, [observation]));
        Assert.Contains("unconfigured", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Sqlite_apply_stays_sequential_after_many_committed_rows_without_full_table_replay()
    {
        string path = Path.Combine(Path.GetTempPath(), "fnd124-scale-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using SqliteInventoryChangeDeliveryCheckpoint checkpoint = new(path);
            for (int ordinal = 1; ordinal <= 40; ordinal++)
            {
                AssertApplyResult(
                    await checkpoint.ApplyAsync(TestStream, [Obs(ordinal, "obs-" + ordinal, new { observed = ordinal })]),
                    ordinal - 1,
                    ordinal,
                    ["obs-" + ordinal]);
            }

            InventoryChangeDeliveryCheckpointRejectedException gap = await Assert.ThrowsAsync<
                InventoryChangeDeliveryCheckpointRejectedException>(() =>
                    checkpoint.ApplyAsync(TestStream, [Obs(42, "obs-42", new { observed = 42 })]));
            Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.SequenceGap, gap.Reason);

            AssertApplyResult(
                await checkpoint.ApplyAsync(TestStream, [Obs(41, "obs-41", new { observed = 41 })]),
                40,
                41,
                ["obs-41"]);
            Assert.Equal(41, checkpoint.ListObservationIdsOrdered().Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Sqlite_path_with_semicolon_cannot_inject_connection_options()
    {
        // Interpolated "Data Source={path}" would treat ";Mode=Memory" as a connection option.
        string path = Path.Combine(Path.GetTempPath(), "fnd124-" + Guid.NewGuid().ToString("N") + ";Mode=Memory.db");
        try
        {
            using SqliteInventoryChangeDeliveryCheckpoint checkpoint = new(path);
            Assert.True(File.Exists(path));
            AssertApplyResult(
                await checkpoint.ApplyAsync(TestStream, [Obs(1, "obs-1", new { observed = 1 })]),
                0,
                1,
                ["obs-1"]);
            Assert.Equal(["obs-1"], checkpoint.ListObservationIdsOrdered());
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static async Task Assert_restart_assurance_scenario_async(
        IInventoryChangeDeliveryCheckpoint checkpoint,
        Func<IInventoryChangeDeliveryCheckpoint, IReadOnlyList<string>> listIds)
    {
        InventoryChangeDeliveryObservation first = Obs(1, "obs-1", new { observed = 1 });
        InventoryChangeDeliveryObservation second = Obs(2, "obs-2", new { observed = 2 });
        InventoryChangeDeliveryObservation third = Obs(3, "obs-3", new { observed = 3 });

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [first]), 0, 1, ["obs-1"]);

        InventoryChangeDeliveryCheckpointRejectedException conflict = await Assert.ThrowsAsync<
            InventoryChangeDeliveryCheckpointRejectedException>(() =>
                checkpoint.ApplyAsync(TestStream, [Obs(1, "obs-1", new { observed = "other" })]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.IdentityConflict, conflict.Reason);
        Assert.Contains("conflicts", conflict.Message, StringComparison.OrdinalIgnoreCase);

        InventoryChangeDeliveryCheckpointRejectedException gap = await Assert.ThrowsAsync<
            InventoryChangeDeliveryCheckpointRejectedException>(() => checkpoint.ApplyAsync(TestStream, [third]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.SequenceGap, gap.Reason);
        Assert.Contains("gap", gap.Message, StringComparison.OrdinalIgnoreCase);

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [first, second]), 1, 2, ["obs-2"]);

        InventoryChangeDeliveryObservation fourthGap = Obs(5, "obs-5", new { observed = 5 });
        InventoryChangeDeliveryCheckpointRejectedException batchGap = await Assert.ThrowsAsync<
            InventoryChangeDeliveryCheckpointRejectedException>(() =>
                checkpoint.ApplyAsync(TestStream, [third, fourthGap]));
        Assert.Equal(InventoryChangeDeliveryCheckpointRejectReason.SequenceGap, batchGap.Reason);

        AssertApplyResult(await checkpoint.ApplyAsync(TestStream, [third]), 2, 3, ["obs-3"]);

        Assert.Equal(["obs-1", "obs-2", "obs-3"], listIds(checkpoint));
    }

    private static async Task AssertExactDuplicateReplayAsync(
        IInventoryChangeDeliveryCheckpoint checkpoint,
        InventoryChangeDeliveryObservation observation,
        Func<IInventoryChangeDeliveryCheckpoint, IReadOnlyList<string>> listIds)
    {
        InventoryChangeDeliveryCheckpointApplyResult result =
            await checkpoint.ApplyAsync(TestStream, [observation, observation]);

        Assert.Equal(0, result.PreviousCheckpoint);
        Assert.Equal(observation.Ordinal, result.Checkpoint);
        Assert.Equal([observation.ObservationId], result.AppliedObservationIds);
        Assert.Equal([observation.ObservationId], listIds(checkpoint));
    }

    private static InventoryChangeDeliveryObservation Obs(int ordinal, string id, object change)
    {
        JsonElement payload = JsonSerializer.SerializeToElement(change);
        return new(ordinal, id, payload);
    }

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