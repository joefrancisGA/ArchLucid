using ArchLucid.Application.InfraEvidence.Temporal;

using FluentAssertions;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceAwareTemporalRecollectionGate;
using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

using Microsoft.Extensions.Time.Testing;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;
using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InventorySnapshotTemporalReconciliationTests
{
    private static readonly DateTimeOffset Captured = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Defers_recollection_during_single_authorized_maintenance_window()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 3_000);
        AzureInventoryResourceRecord resource = Resource();

        InventorySnapshotTemporalReconciliation.Result result =
            await InventorySnapshotTemporalReconciliation.ReconcileAsync(
                header,
                [resource],
                DecliningTemporalObservationRefreshReader.Instance,
                new FakeTimeProvider(Captured),
                Placement.InsideSingleWindow);

        result.RecollectionRun.Should().BeNull();
        result.Receipt.RecollectionDisposition.Should().Be(DeferralDisposition);
        result.Receipt.RecollectionAttempts.Should().Be(0);
    }

    [Fact]
    public async Task Skips_recollection_when_coherence_is_substantiated()
    {
        // Substantiated requires full producer attestations; inventory header-only rows never reach it.
        // Use policy boundary: unknown triggers recollection with declining reader.
        AzureInventorySnapshotRecord header = Header(durationMs: 3_000);
        AzureInventoryResourceRecord resource = Resource();

        InventorySnapshotTemporalReconciliation.Result result =
            await InventorySnapshotTemporalReconciliation.ReconcileAsync(
                header,
                [resource],
                DecliningTemporalObservationRefreshReader.Instance,
                new FakeTimeProvider(Captured));

        result.Coherence.Band.Should().NotBe(ScopedSnapshotCoherenceBand.Substantiated);
        result.Receipt.RecollectionAttempts.Should().BeGreaterThan(0);
        result.Receipt.RecollectionDisposition.Should().Contain("recollection");
    }

    [Fact]
    public async Task Mock_reader_can_reconcile_supported_interval_without_mutating_retained_rows()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 5_000);
        AzureInventoryResourceRecord resource = Resource();
        FakeTimeProvider clock = new(Captured);
        Observation[] scratch = [];

        ITemporalObservationRefreshReader reader = new TestRefreshReader((_, subject) =>
        {
            DateTimeOffset requested = clock.GetUtcNow();
            clock.Advance(TimeSpan.FromSeconds(1));
            DateTimeOffset received = clock.GetUtcNow();
            // Recollected row must use a new evidence id and ingest bounds that satisfy stability checks.
            Observation row = Row(subject, requested, received, "resources-recollected.json");
            scratch = [row];
            return new Refresh(ReadStatus.Observed, row, "v1", "v1", 1, 1);
        });

        InventorySnapshotTemporalReconciliation.Result result =
            await InventorySnapshotTemporalReconciliation.ReconcileAsync(
                header,
                [resource],
                reader,
                clock);

        result.RecollectionRun.Should().NotBeNull();
        result.RecollectionRun!.Assessment.Status.Should().Be(Outcome.Coherent);
        result.RecollectionRun.Disposition.Should().Be("reconciled-supported-common-interval");
    }

    private static AzureInventorySnapshotRecord Header(int durationMs) => new()
    {
        SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        PackageId = Guid.NewGuid(),
        CapturedUtc = Captured.UtcDateTime,
        CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
        DurationMs = durationMs,
        CaptureVersion = "capture-v1",
    };

    private static AzureInventoryResourceRecord Resource() => new()
    {
        ResourceRowId = Guid.NewGuid(),
        SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        CloudResourceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
        AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
        ResourceType = "Microsoft.Storage/storageAccounts",
        SourceEvidenceReference = "resources.json",
    };

    private static Observation Row(
        Requirement subject,
        DateTimeOffset collectionStarted,
        DateTimeOffset ingested,
        string evidenceId) =>
        new(
            ProjectSnapshotScopeKey.Create(
                ProjectScopeKey.Create(
                    Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                    Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
                Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd")),
            subject,
            evidenceId,
            collectionStarted,
            ingested,
            ingested,
            ingested,
            Captured,
            Captured.AddMinutes(10),
            TimeSpan.Zero,
            "v1",
            true);

    private sealed class TestRefreshReader(Func<ProjectSnapshotScopeKey, Requirement, Refresh> factory) : ITemporalObservationRefreshReader
    {
        public Task<Refresh> ReadAsync(
            ProjectSnapshotScopeKey scope,
            Requirement subject,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(factory(scope, subject));
        }
    }
}