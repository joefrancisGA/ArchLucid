using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RetainedSecurityEvidencePathTemporalProducerTests
{
    private static readonly DateTimeOffset Captured = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Classify_returns_unknown_when_capture_window_missing()
    {
        AzureInventorySnapshotRecord header = SnapshotHeader(missingCapturedUtc: true);
        SecurityEvidencePathRecord path = Path(PathKind.IntendedReachability);
        SecurityEvidencePathHopRecord hop = Hop(1);

        TemporalAttackPathCompatibilityAssessment assessment =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(Scope(), path, [hop], header);

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Unknown);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.InvalidCollectionWindow);
    }

    [Fact]
    public void Classify_returns_unknown_when_hop_validity_not_proven()
    {
        AzureInventorySnapshotRecord header = SnapshotHeader(durationMs: 4_000);
        SecurityEvidencePathRecord path = Path(PathKind.IntendedReachability);
        SecurityEvidencePathHopRecord hop = Hop(1);

        TemporalAttackPathCompatibilityAssessment assessment =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(Scope(), path, [hop], header);

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Unknown);
        assessment.Reason.Should().Be("missing-ambiguous-or-unproven-validity");
    }

    [Fact]
    public void Non_reachability_semantics_stays_unknown_without_inferring_ordering()
    {
        AzureInventorySnapshotRecord header = SnapshotHeader(durationMs: 1_000);
        SecurityEvidencePathRecord path = Path(PathKind.Privilege);

        TemporalAttackPathCompatibilityAssessment assessment =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(Scope(), path, [Hop(1)], header);

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Unknown);
        assessment.Reason.Should().Be("unsupported-path-temporal-semantics");
    }

    [Fact]
    public void Classify_is_deterministic_for_same_retained_path_inputs()
    {
        AzureInventorySnapshotRecord header = SnapshotHeader(durationMs: 2_000, captureVersion: "v1");
        SecurityEvidencePathRecord path = Path(PathKind.IntendedReachability);
        SecurityEvidencePathHopRecord hop = Hop(1);

        TemporalAttackPathCompatibilityAssessment first =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(Scope(), path, [hop], header);
        TemporalAttackPathCompatibilityAssessment second =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(Scope(), path, [hop], header);

        first.Should().BeEquivalentTo(second);
    }

    private static ProjectSnapshotScopeKey Scope() => ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
        Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));

    private static AzureInventorySnapshotRecord SnapshotHeader(
        bool missingCapturedUtc = false,
        int? durationMs = null,
        string? captureVersion = null) => new()
    {
        SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        PackageId = Guid.NewGuid(),
        CapturedUtc = missingCapturedUtc ? null : Captured.UtcDateTime,
        CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
        DurationMs = durationMs,
        CaptureVersion = captureVersion,
    };

    private static SecurityEvidencePathRecord Path(PathKind kind) => new()
    {
        PathId = Guid.NewGuid(),
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        PathKind = kind,
        PathConfidenceBand = PathConfidenceBand.HighlyLikely,
    };

    private static SecurityEvidencePathHopRecord Hop(int ordinal) => new()
    {
        HopRowId = Guid.NewGuid(),
        PathId = Guid.NewGuid(),
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        HopOrdinal = ordinal,
        CloudResourceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
        EvidenceReference = "reachability-hop.json",
        HopConfidenceBand = PathConfidenceBand.HighlyLikely,
    };
}