using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceAwareTemporalRecollectionGate;
using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

using Microsoft.Extensions.Time.Testing;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RetainedPathTemporalReconciliationTests
{
    [Fact]
    public async Task Orders_terminal_hop_first_then_runs_declining_reader_to_exhaustion()
    {
        DateTimeOffset captured = new(2026, 10, 2, 12, 0, 0, TimeSpan.Zero);
        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            Guid.NewGuid());

        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = scope.SnapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = Guid.NewGuid(),
            CapturedUtc = captured.UtcDateTime,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            DurationMs = 2_000,
        };

        Guid terminalResource = Guid.NewGuid();
        Guid earlyResource = Guid.NewGuid();
        SecurityEvidencePathRecord path = new()
        {
            PathId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = scope.SnapshotId,
            PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = PathConfidenceBand.HighlyLikely,
        };

        SecurityEvidencePathHopRecord[] hops =
        [
            Hop(1, earlyResource, "early.json"),
            Hop(3, terminalResource, "terminal.json"),
        ];

        RetainedPathTemporalReconciliation.Result result =
            await RetainedPathTemporalReconciliation.ReconcileAsync(
                scope,
                path,
                hops,
                header,
                DecliningTemporalObservationRefreshReader.Instance,
                new FakeTimeProvider(captured));

        result.Compatibility.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Unknown);
        result.Receipt.RecollectionAttempts.Should().Be(TemporalRecollectionBudgetLimits.DefaultAttemptLimit);
        result.Receipt.Source.Should().Be(RetainedPathTemporalReconciliation.SourceIntendedReachability);
    }

    [Fact]
    public async Task Defers_path_recollection_during_single_authorized_maintenance_window()
    {
        DateTimeOffset captured = new(2026, 10, 2, 12, 0, 0, TimeSpan.Zero);
        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            Guid.NewGuid());

        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = scope.SnapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = Guid.NewGuid(),
            CapturedUtc = captured.UtcDateTime,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            DurationMs = 2_000,
        };

        SecurityEvidencePathRecord path = new()
        {
            PathId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = scope.SnapshotId,
            PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = PathConfidenceBand.HighlyLikely,
        };

        SecurityEvidencePathHopRecord[] hops =
        [
            Hop(1, Guid.NewGuid(), "early.json"),
            Hop(3, Guid.NewGuid(), "terminal.json"),
        ];

        RetainedPathTemporalReconciliation.Result result =
            await RetainedPathTemporalReconciliation.ReconcileAsync(
                scope,
                path,
                hops,
                header,
                DecliningTemporalObservationRefreshReader.Instance,
                new FakeTimeProvider(captured),
                Placement.InsideSingleWindow);

        result.RecollectionRun.Should().BeNull();
        result.Receipt.RecollectionDisposition.Should().Be(DeferralDisposition);
        result.Receipt.RecollectionAttempts.Should().Be(0);
    }

    private static SecurityEvidencePathHopRecord Hop(int ordinal, Guid resourceId, string receipt) => new()
    {
        HopRowId = Guid.NewGuid(),
        PathId = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        HopOrdinal = ordinal,
        CloudResourceId = resourceId,
        EvidenceReference = receipt,
        HopConfidenceBand = PathConfidenceBand.HighlyLikely,
    };
}