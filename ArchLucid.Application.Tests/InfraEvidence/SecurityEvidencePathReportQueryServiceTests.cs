using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityEvidencePathReportQueryServiceTests
{
    [Theory]
    [InlineData(false, "network")]
    [InlineData(true, "network")]
    [InlineData(false, "shared-key")]
    [InlineData(true, "shared-key")]
    [InlineData(false, "tls")]
    [InlineData(true, "tls")]
    public async Task Only_authorized_reports_include_latest_inventory_provenance(bool foreignSnapshot, string family)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid snapshotId = Guid.NewGuid(), pathId = Guid.NewGuid(), legacyPathId = Guid.NewGuid(), unrankedPathId = Guid.NewGuid();
        var key = ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotId);
        DateTime captured = new(2026, 11, 25, 1, 0, 0, DateTimeKind.Utc);
        var evidence = new PublicNetworkAccessVerificationEvidence(
            "azure-inventory-public-network-access/1", scope.TenantId, scope.WorkspaceId, scope.ProjectId,
            Guid.NewGuid(), "publicNetworkAccess", 24);
        var observation = new PublicNetworkAccessVerification(
            Guid.NewGuid(), PublicNetworkAccessVerificationOutcome.Contradicted, snapshotId, captured) { Evidence = evidence };
        var sharedObservation = new StorageSharedKeyVerification(Guid.NewGuid(),
            StorageSharedKeyVerificationOutcome.Contradicted, snapshotId, captured, Guid.NewGuid())
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, ObservedEnabled = true,
        };
        var tlsObservation = new StorageMinimumTlsVerification(observation.CloudResourceId,
            StorageMinimumTlsOutcome.Contradicted, snapshotId, captured, Guid.NewGuid(), "1.1")
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
        };
        var probe = new InventoryFalsificationProbe(InventoryFalsificationOutcome.Refuted,
            "The explicit Azure property only.", family == "network" ? observation : null)
        {
            StorageSharedKeyAccess = family == "shared-key" ? sharedObservation : null,
            StorageMinimumTls = family == "tls" ? tlsObservation : null,
        };
        var recorded = new SecurityEvidencePathVerificationRecord(pathId, Guid.NewGuid(), captured.AddMinutes(1), probe);

        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
        Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new(MockBehavior.Strict);
        Mock<ISecurityEvidencePathExplanationRepository> explanations = new(MockBehavior.Strict);
        AzureInventorySnapshotRecord snapshotRecord = new()
        {
            SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = foreignSnapshot ? Guid.NewGuid() : scope.ProjectId,
        };
        snapshots.Setup(r => r.TryGetBySnapshotIdAsync(scope, snapshotId, CancellationToken.None)).ReturnsAsync(snapshotRecord);
        snapshots.Setup(r => r.TryGetCanonicalSnapshotDetailAsync(scope, snapshotId, CancellationToken.None))
            .ReturnsAsync(new AzureInventorySnapshotDetailReadModel { Header = snapshotRecord, Resources = [] });
        paths.Setup(r => r.ListBySnapshotAsync(key, CancellationToken.None))
            .ReturnsAsync([CreatePath(pathId), CreatePath(legacyPathId), CreatePath(unrankedPathId)]);
        paths.Setup(r => r.ListWithHopsBySnapshotAsync(key, CancellationToken.None)).ReturnsAsync([]);
        paths.Setup(r => r.ListHopEdgeTypesBySnapshotAsync(key, CancellationToken.None)).ReturnsAsync([]);
        paths.Setup(r => r.ListHopsByPathInScopeAsync(scope.ToProjectScopeKey(), It.IsAny<Guid>(), CancellationToken.None))
            .ReturnsAsync([]);
        ranks.Setup(r => r.ListBySnapshotAsync(key, CancellationToken.None))
            .ReturnsAsync([CreateRank(pathId, 1), CreateRank(legacyPathId, 2)]);
        coverage.Setup(r => r.ListBySnapshotAsync(scope, snapshotId, CancellationToken.None)).ReturnsAsync([]);
        explanations.Setup(r => r.ListLatestVerificationByPathsAsync(
                scope, snapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { pathId, legacyPathId })), CancellationToken.None))
            .ReturnsAsync([
                recorded,
                recorded with { PathId = unrankedPathId },
                recorded with
                {
                    PathId = legacyPathId,
                    Verification = family switch
                    {
                        "shared-key" => probe with { StorageSharedKeyAccess = sharedObservation with { SnapshotId = Guid.NewGuid() } },
                        "tls" => probe with { StorageMinimumTls = tlsObservation with { SnapshotId = Guid.NewGuid() } },
                        _ => probe with { Verification = observation with { SnapshotId = Guid.NewGuid() } },
                    },
                },
                recorded with
                {
                    PathId = legacyPathId,
                    Verification = family switch
                    {
                        "shared-key" => probe with { StorageSharedKeyAccess = sharedObservation with { ProjectId = Guid.NewGuid() } },
                        "tls" => probe with { StorageMinimumTls = tlsObservation with { ProjectId = Guid.NewGuid() } },
                        _ => probe with { Verification = observation with { Evidence = evidence with { ProjectId = Guid.NewGuid() } } },
                    },
                },
                recorded with
                {
                    PathId = legacyPathId,
                    Verification = probe with { Outcome = InventoryFalsificationOutcome.SurvivedWithinTestedScope },
                },
                recorded with
                {
                    PathId = legacyPathId,
                    Verification = probe with
                    {
                        StorageMinimumTls = tlsObservation, StorageSharedKeyAccess = sharedObservation,
                    },
                },
            ]);

        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repository => repository.TryGetAsync(scope.ToProjectScopeKey(), snapshotId, CancellationToken.None))
            .ReturnsAsync((SecureNowAnalysisRecoveryJob?)null);
        SecurityEvidencePathReportQueryService sut = new(snapshots.Object, paths.Object, ranks.Object, coverage.Object,
            explanations.Object, jobs.Object);
        var report = await sut.TryGetReportAsync(scope, snapshotId);

        if (foreignSnapshot)
        {
            report.Should().BeNull();
            paths.VerifyNoOtherCalls();
            explanations.VerifyNoOtherCalls();
            jobs.VerifyNoOtherCalls();
            return;
        }

        report.Should().NotBeNull();
        report!.AnalysisCoverage!.CanAssertAbsence.Should().BeFalse();
        report.AnalysisCoverage.ReasonCodes.Should().Contain("path_ranking_missing");
        jobs.VerifyAll();
        report.VulnerableAttackPaths.Select(p => p.PathId).Should().Equal(pathId, legacyPathId);
        var actual = report.InventoryVerifications.Should().ContainSingle().Which;
        actual.PathId.Should().Be(pathId);
        actual.ExplanationId.Should().Be(recorded.ExplanationId);
        actual.RecordedUtc.Should().Be(recorded.RecordedUtc);
        actual.Verification.Should().Be(probe);
        explanations.Verify(r => r.ListLatestVerificationByPathsAsync(
            scope, snapshotId, It.IsAny<IReadOnlyList<Guid>>(), CancellationToken.None), Times.Once);

        SecurityEvidencePathRecord CreatePath(Guid id) => new()
        {
            PathId = id, SnapshotId = snapshotId, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed,
        };
        SecurityEvidencePathRankRecord CreateRank(Guid id, int order) => new()
        {
            PathId = id, SnapshotId = snapshotId, RankOrder = order,
        };
    }

    [Fact]
    public async Task Mismatched_path_receipt_withholds_verified_coverage_without_reading_a_sibling_snapshot()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid snapshotA = Guid.NewGuid();
        Guid snapshotB = Guid.NewGuid();
        Guid pathA = Guid.NewGuid();
        ProjectSnapshotScopeKey keyA = ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotA);
        const string markerA = "snapshot-a-terminal";
        const string markerBOnly = "snapshot-b-only-terminal";

        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = snapshotA, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            SubscriptionId = Guid.NewGuid().ToString("D"), CapturedUtc = DateTime.UtcNow, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            CaptureMethod = AzureInventoryCaptureMethod.HostedReader, CaptureVersion = "v1", CollectorVersion = "v1",
            ResourceCount = 2, RelationshipCount = 1, CompletenessScore = 1m, ContentHashSha256 = Enumerable.Repeat((byte)0xAA, 32).ToArray(),
        };
        snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotA, CancellationToken.None)).ReturnsAsync(header);
        snapshots.Setup(repository => repository.TryGetCanonicalSnapshotDetailAsync(scope, snapshotA, CancellationToken.None))
            .ReturnsAsync(new AzureInventorySnapshotDetailReadModel { Header = header, Resources = [] });

        Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        paths.Setup(repository => repository.ListBySnapshotAsync(keyA, CancellationToken.None))
            .ReturnsAsync([new SecurityEvidencePathRecord
            {
                PathId = pathA, SnapshotId = snapshotA, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed,
            }]);
        paths.Setup(repository => repository.ListHopEdgeTypesBySnapshotAsync(keyA, CancellationToken.None)).ReturnsAsync([]);
        paths.Setup(repository => repository.ListHopsByPathInScopeAsync(scope.ToProjectScopeKey(), pathA, CancellationToken.None))
            .ReturnsAsync([new SecurityEvidencePathHopRecord
            {
                PathId = pathA, HopOrdinal = 1, ToNodeId = markerA, FromNodeId = "principal", EdgeType = "CAN_READ",
                TenantId = scope.TenantId, HopConfidenceBand = PathConfidenceBand.Confirmed,
            }]);
        paths.Setup(repository => repository.ListWithHopsBySnapshotAsync(keyA, CancellationToken.None))
            .ReturnsAsync([new SecurityEvidencePathWithHops(
                new SecurityEvidencePathRecord
                {
                    PathId = pathA, SnapshotId = snapshotA, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed,
                },
                [new SecurityEvidencePathHopRecord
                {
                    PathId = pathA, HopOrdinal = 1, ToNodeId = markerA, FromNodeId = "principal", EdgeType = "CAN_READ",
                    TenantId = scope.TenantId, HopConfidenceBand = PathConfidenceBand.Confirmed,
                }])]);

        Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
        ranks.Setup(repository => repository.ListBySnapshotAsync(keyA, CancellationToken.None))
            .ReturnsAsync([new SecurityEvidencePathRankRecord { PathId = pathA, SnapshotId = snapshotA, RankOrder = 1 }]);

        Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new(MockBehavior.Strict);
        coverage.Setup(repository => repository.ListBySnapshotAsync(scope, snapshotA, CancellationToken.None)).ReturnsAsync([]);

        Mock<ISecurityEvidencePathExplanationRepository> explanations = new(MockBehavior.Strict);
        explanations.Setup(repository => repository.ListLatestVerificationByPathsAsync(
                scope, snapshotA, It.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { pathA })), CancellationToken.None))
            .ReturnsAsync([]);

        SecureNowDependencyReceipt siblingReceipt = new(
            SecureNowDependencyReceipt.CurrentSchema, snapshotB, new string('e', 64), new string('c', 64), new string('p', 64));
        SecureNowAnalysisRecoveryJob job = new() { Outcome = AnalysisStageOutcome.Succeeded, InputVersion = "input-v1" };
        AnalysisRecoveryClaim claim = new()
        {
            State = "succeeded", InputVersion = "input-v1", ResultReference = JsonSerializer.Serialize(siblingReceipt),
        };
        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repository => repository.TryGetAsync(scope.ToProjectScopeKey(), snapshotA, CancellationToken.None)).ReturnsAsync(job);
        Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
        checkpoints.Setup(repository => repository.ReadAsync(
                new AnalysisRecoveryStageKey(scope.ToProjectScopeKey(), "securenow", snapshotA, "job"), CancellationToken.None))
            .ReturnsAsync(claim);

        SecureNowDependencyInputs inputs = new(
            new AnalysisDependencyConfiguration(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()),
            snapshots.Object, paths.Object, coverage.Object,
            Mock.Of<ArchLucid.Application.InfraEvidence.SecurityAssetAssertions.ISecurityAssetAssertionResolver>(),
            ranks.Object, Mock.Of<IRemediationPatternRepository>(), checkpoints.Object,
            Mock.Of<ArchLucid.Core.Persistence.ApplicationPorts.Architecture.IArchitectureDiagramReconciliationRepository>(),
            TimeProvider.System);

        SecurityEvidencePathReportQueryService sut = new(snapshots.Object, paths.Object, ranks.Object, coverage.Object,
            explanations.Object, jobs.Object, checkpoints.Object, inputs);
        var report = await sut.TryGetReportAsync(scope, snapshotA);

        report.Should().NotBeNull();
        report!.SnapshotId.Should().Be(snapshotA);
        report.AnalysisCoverage!.CanAssertAbsence.Should().BeFalse();
        report.AnalysisCoverage.ReasonCodes.Should().Contain("stale_inventory_binding");
        report.VulnerableAttackPaths.Should().ContainSingle(path => path.SnapshotId == snapshotA);
        JsonSerializer.Serialize(report).Should().NotContain(markerBOnly);
        paths.Verify(repository => repository.ListBySnapshotAsync(
            It.Is<ProjectSnapshotScopeKey>(key => key.SnapshotId == snapshotA), CancellationToken.None), Times.Once);
        paths.Verify(repository => repository.ListBySnapshotAsync(
            It.Is<ProjectSnapshotScopeKey>(key => key.SnapshotId == snapshotB), CancellationToken.None), Times.Never);
    }
}
