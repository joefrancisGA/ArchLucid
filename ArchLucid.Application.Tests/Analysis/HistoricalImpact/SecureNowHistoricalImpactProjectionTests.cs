using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Tests.Analysis.HistoricalImpact;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowHistoricalImpactProjectionTests
{
    [Theory]
    [InlineData("verified")]
    [InlineData("tampered_paths")]
    [InlineData("wrong_project")]
    [InlineData("wrong_snapshot")]
    [InlineData("legacy")]
    [InlineData("wrong_admission")]
    public async Task Only_an_exact_scoped_receipt_establishes_its_recorded_negative_conclusion(string test)
    {
        DateTimeOffset now = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var key = ProjectScopeKey.From(scope);
        Guid snapshotId = Guid.NewGuid();
        AzureInventorySnapshotRecord snapshot = new()
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = test == "wrong_project" ? Guid.NewGuid() : scope.ProjectId,
            SnapshotId = snapshotId, CapturedUtc = now.UtcDateTime.AddHours(-1), ContentHashSha256 = new byte[32],
            CompletenessScore = 1m, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
        };
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, snapshotId, CancellationToken.None)).ReturnsAsync(snapshot);
        Mock<ISecurityEvidencePathSearchCoverageRepository> gaps = new(MockBehavior.Strict);
        gaps.Setup(repo => repo.ListBySnapshotAsync(scope, snapshotId, CancellationToken.None)).ReturnsAsync([]);
        Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        paths.Setup(repo => repo.ListWithHopsBySnapshotAsync(
            ProjectSnapshotScopeKey.Create(key, snapshotId), CancellationToken.None)).ReturnsAsync([]);
        Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
        var inputs = new SecureNowDependencyInputs(new SecureNowDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object, paths.Object, gaps.Object, Mock.Of<ISecurityAssetAssertionResolver>(),
            Mock.Of<ISecurityEvidencePathRankRepository>(), Mock.Of<IRemediationPatternRepository>(),
            checkpoints.Object, Mock.Of<IArchitectureDiagramReconciliationRepository>(), clock);
        string configuration = new('A', 64);
        string algorithm = new('B', 64);
        var receipt = await inputs.CreateReceiptAsync(scope, snapshot, configuration, 24, true, CancellationToken.None);
        Assert.NotNull(receipt);
        receipt = receipt with
        {
            AlgorithmSetVersion = algorithm,
            Paths = test == "tampered_paths" ? new string('D', 64) : receipt.Paths,
            SnapshotId = test == "wrong_snapshot" ? Guid.NewGuid() : receipt.SnapshotId
        };
        checkpoints.Setup(repo => repo.ReadAsync(new AnalysisRecoveryStageKey(key, "securenow", snapshotId, "job"), CancellationToken.None))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "succeeded", InputVersion = new string('E', 64),
                ResultReference = test == "legacy" ? snapshotId.ToString("D") : JsonSerializer.Serialize(receipt)
            });

        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repo => repo.TryGetAsync(key, snapshotId, CancellationToken.None)).ReturnsAsync(new SecureNowAnalysisRecoveryJob
        {
            TenantId = key.TenantId, WorkspaceId = key.WorkspaceId, ProjectId = key.ProjectId, SnapshotId = snapshotId,
            Outcome = "succeeded", InputVersion = new string(test == "wrong_admission" ? 'A' : 'E', 64)
        });
        clock.Advance(TimeSpan.FromDays(90));
        var source = await new SecureNowHistoricalImpactProjection(inputs, jobs.Object).ReadAsync(scope, snapshotId, CancellationToken.None);

        if (test != "verified")
        {
            Assert.Null(source);
            if (test == "wrong_project")
                checkpoints.VerifyNoOtherCalls();
            return;
        }

        Assert.NotNull(source);
        var index = new HistoricalReverseDependencyIndex(key, source.Records.Select(record => record.Bind(key)));
        var defect = new Defect(ComponentKind.Algorithm, "securenow.paths.algorithm-set", [], [algorithm]);
        var unrelated = defect with { ComponentId = "securenow.drift" };
        var differentVersion = defect with { Sha256Digests = [new string('C', 64)] };
        Assert.Equal(ImpactState.ConfirmedExposure, NegativeState(defect));
        Assert.Equal(ImpactState.UnknownLineage, NegativeState(unrelated));
        Assert.Equal(ImpactState.DemonstrablyUnaffected, NegativeState(differentVersion));

        ImpactState NegativeState(Defect signature) =>
            Assert.Single(index.Assess(key, signature), row => row.Kind == RecordKind.NegativeConclusion).State;
    }
}
