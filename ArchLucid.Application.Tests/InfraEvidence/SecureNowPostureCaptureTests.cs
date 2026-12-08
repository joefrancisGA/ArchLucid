using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowPostureCaptureTests
{
    private static readonly ProjectSnapshotScopeKey Key =
        ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
    private const string Asset = "/subscriptions/test/resourcegroups/demo/providers/Microsoft.Storage/storageAccounts/demo";
    private static readonly Guid AssetId = Guid.NewGuid();

    [Fact]
    public void Two_verified_paths_to_one_exact_asset_preserve_both_citations_without_double_counting()
    {
        var first = Path(Key.Project);
        var second = Path(Key.Project);
        var projected = SecureNowPostureCapture.ProjectPaths(Key, [second, first], [Resource(Asset)]);
        Assert.True(projected.Complete);
        var frozen = PostureLedger.Freeze(new(Key.SnapshotId, Guid.NewGuid(), DateTime.UnixEpoch,
            new string('A', 64), new string('B', 64), true, projected.Exposures));
        var exposure = Assert.Single(frozen.Exposures);
        Assert.Equal(AssetId, exposure.AssetId);
        Assert.Equal(new[] { first.Path.PathId, second.Path.PathId }.Order(), exposure.PathIds);
        Assert.Equal(PostureLedger.IntendedExposureScenarioId, exposure.ScenarioId);
    }

    [Fact]
    public void Neither_ambiguous_inventory_nor_unsubstantiated_or_foreign_path_becomes_zero_exposure()
    {
        ProjectScopeKey foreign = ProjectScopeKey.Create(Key.TenantId, Key.WorkspaceId, Guid.NewGuid());

        foreach (var result in new[]
        {
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project)], [Resource(Asset), Resource(Asset.ToLowerInvariant())]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project, PathConfidenceBand.InsufficientEvidence)], [Resource(Asset)]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(foreign)], [Resource(Asset)]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project)], []),
        })
        {
            Assert.False(result.Complete);
            Assert.Empty(result.Exposures);
        }
    }

    [Fact]
    public async Task Unavailable_coverage_does_not_take_the_immutable_key_and_verified_replay_can_record_it()
    {
        var (capture, ledger) = await PreviewAsync("unavailable");

        Assert.Equal(PostureLedger.WriteResult.SourceUnavailable, await capture.CaptureAsync(Key.SnapshotId, default));
        ledger.Verify(x => x.AppendAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<PostureLedger.Observation>(), default), Times.Never);
        Assert.Equal(PostureLedger.WriteResult.Recorded, await capture.CaptureAsync(Key.SnapshotId, default));
        ledger.Verify(x => x.AppendAsync(Key.Project,
            It.Is<PostureLedger.Observation>(o => o.Complete && o.CaptureId == Key.SnapshotId && o.Exposures.Length == 1
                && o.Format == PostureLedger.FormatCurrent && o.Comparison != null && o.Binding != null
                && o.Exposures[0].ScenarioId == PostureLedger.IntendedExposureScenarioId && o.Exposures[0].SeverityBand == null),
            default), Times.Once);
    }

    [Theory]
    [InlineData("truncated")]
    [InlineData("foreign")]
    public async Task A_torn_inventory_read_does_not_record_an_incomplete_replacement(string failure)
    {
        var (capture, ledger) = await PreviewAsync(failure);
        Assert.Equal(PostureLedger.WriteResult.SourceUnavailable, await capture.CaptureAsync(Key.SnapshotId, default));
        ledger.Verify(x => x.AppendAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<PostureLedger.Observation>(), default), Times.Never);
    }

    private static async Task<(SecureNowPostureCapture Capture, Mock<IPostureObservationLedger> Ledger)> PreviewAsync(
        string failure)
    {
        DateTimeOffset now = new(2026, 11, 27, 19, 0, 0, TimeSpan.Zero);
        FakeTimeProvider clock = new(now);
        ScopeContext scope = new() { TenantId = Key.TenantId, WorkspaceId = Key.WorkspaceId, ProjectId = Key.ProjectId };
        var header = new AzureInventorySnapshotRecord
        {
            TenantId = Key.TenantId, WorkspaceId = Key.WorkspaceId, ProjectId = Key.ProjectId, SnapshotId = Key.SnapshotId,
            SubscriptionId = Guid.NewGuid().ToString("D"), CapturedUtc = now.UtcDateTime.AddMinutes(-5),
            CaptureVersion = "capture-v1", CollectorVersion = "collector-v1", CaptureMethod = AzureInventoryCaptureMethod.HostedReader,
            ResourceCount = 1, CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
            ContentHashSha256 = new byte[32],
        };
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.TryGetBySnapshotIdAsync(scope, Key.SnapshotId, default)).ReturnsAsync(header);
        snapshots.Setup(x => x.TryGetCanonicalSnapshotDetailAsync(scope, Key.SnapshotId, default)).ReturnsAsync(new AzureInventorySnapshotDetailReadModel
        {
            Header = header,
            Resources = failure switch
            {
                "truncated" => [],
                "foreign" => [new AzureInventoryResourceRecord { TenantId = Guid.NewGuid(), SnapshotId = Key.SnapshotId }],
                _ => [Resource(Asset)],
            },
        });
        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(x => x.ListWithHopsBySnapshotAsync(Key, default)).ReturnsAsync([Path(Key.Project)]);
        Mock<ISecurityEvidencePathSearchCoverageRepository> searchCoverage = new();
        searchCoverage.Setup(x => x.ListBySnapshotAsync(scope, Key.SnapshotId, default)).ReturnsAsync([]);
        Mock<IAnalysisRecoveryRepository> checkpoints = new();
        var inputs = new SecureNowDependencyInputs(new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object, paths.Object, searchCoverage.Object, Mock.Of<ISecurityAssetAssertionResolver>(),
            Mock.Of<ISecurityEvidencePathRankRepository>(), Mock.Of<IRemediationPatternRepository>(), checkpoints.Object,
            Mock.Of<IArchitectureDiagramReconciliationRepository>(), clock);
        string version = new('A', 64);
        var receipt = await inputs.CreateReceiptAsync(scope, header, version, 24, true, default);
        Assert.NotNull(receipt);
        var detail = new ResourceAnalysisCoverageDetail(ResourceAnalysisCoverageProjection.Schema,
            AnalysisCoverageStates.Complete, Key.SnapshotId, new Dictionary<string, int>(), 0, []);
        string blob = JsonSerializer.Serialize(detail, AuditJsonSerializationOptions.Instance);
        receipt = receipt with
        {
            SettingsSha256 = new string('B', 64), AlgorithmSetVersion = new string('C', 64),
            ResourceAnalysisCoverageIncomplete = false, ResourceAnalysisCoverageDigest = AnalysisDependencyFingerprint.Digest(blob),
        };
        checkpoints.Setup(x => x.ReadAsync(new AnalysisRecoveryStageKey(Key.Project, "securenow", Key.SnapshotId, "job"), default))
            .ReturnsAsync(new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = JsonSerializer.Serialize(receipt) });
        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new();
        jobs.Setup(x => x.TryGetAsync(Key.Project, Key.SnapshotId, default)).ReturnsAsync(new SecureNowAnalysisRecoveryJob
        {
            TenantId = Key.TenantId, WorkspaceId = Key.WorkspaceId, ProjectId = Key.ProjectId, SnapshotId = Key.SnapshotId,
            InputVersion = version, Outcome = "succeeded",
        });
        Mock<IArtifactBlobStore> blobs = new();
        blobs.Setup(x => x.TryGetExistingUriAsync("artifact-contents", It.IsAny<string>(), default)).ReturnsAsync("local-proof");
        blobs.SetupSequence(x => x.ReadAsync("local-proof", default)).ReturnsAsync((string?)null).ReturnsAsync(blob);
        var coverage = new SecureNowResourceCoverageArtifact(blobs.Object, NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        Mock<IPostureObservationLedger> ledger = new();
        ledger.Setup(x => x.AppendAsync(Key.Project, It.IsAny<PostureLedger.Observation>(), default)).ReturnsAsync(PostureLedger.WriteResult.Recorded);
        var current = Mock.Of<IScopeContextProvider>(x => x.GetCurrentScope() == scope);
        return (new(inputs, jobs.Object, snapshots.Object, coverage, ledger.Object, current, clock,
            NullLogger<SecureNowPostureCapture>.Instance), ledger);
    }

    private static AzureInventoryResourceRecord Resource(string arm) => new()
    {
        TenantId = Key.TenantId, SnapshotId = Key.SnapshotId, CloudResourceId = AssetId, AzureResourceId = arm,
    };

    private static SecurityEvidencePathWithHops Path(ProjectScopeKey project,
        PathConfidenceBand band = PathConfidenceBand.HighlyLikely)
    {
        Guid path = Guid.NewGuid();
        return new(new()
        {
            TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
            SnapshotId = Key.SnapshotId, PathId = path, PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = band,
        }, [new() { PathId = path, TenantId = project.TenantId, HopOrdinal = 1, ToNodeId = Asset, HopConfidenceBand = band }]);
    }
}
