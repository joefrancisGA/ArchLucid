using ArchLucid.ArtifactSynthesis.Interfaces;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ContextIngestion.Interfaces;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Scoping;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.KnowledgeGraph.Interfaces;
using ArchLucid.KnowledgeGraph.Caching;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Moq;

namespace ArchLucid.Persistence.Tests.Queries;
[Trait("Category", "Unit")]

public sealed class AuthorityQueryServiceGetRunDetailArtifactBundleTests
{
    [Theory]
    [InlineData(typeof(InMemoryAuthorityQueryService))]
    [InlineData(typeof(DapperAuthorityQueryService))]
    public async Task GetRunDetailAsync_default_omits_artifact_bodies_opt_in_loads_bodies(
        Type implementationType)
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId };

        RunRecord run = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ScopeProjectId = projectId,
            RunId = runId,
            ProjectId = "default",
            GoldenManifestId = manifestId,
        };

        ArtifactBundle bundle = new() { ManifestId = manifestId, BundleId = Guid.NewGuid() };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(run);

        Mock<IContextSnapshotRepository> contextSnapshots = new();
        Mock<IGraphSnapshotRepository> graphSnapshots = new();
        Mock<IFindingsSnapshotRepository> findingsSnapshots = new();
        Mock<IDecisionTraceRepository> traces = new();
        Mock<IGoldenManifestRepository> manifests = new();
        Mock<IArtifactBundleRepository> bundles = new();
        bundles
            .Setup(b => b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);
        bundles
            .Setup(b => b.GetByManifestIdAsync(scope, manifestId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);

        Mock<IAgentExecutionTraceRepository> traceRows = CreateTraceRepoStub();

        IAuthorityQueryService sut = CreateQueryService(
            implementationType,
            runs.Object,
            contextSnapshots.Object,
            graphSnapshots.Object,
            findingsSnapshots.Object,
            traces.Object,
            manifests.Object,
            bundles.Object,
            traceRows.Object);

        RunDetailDto? defaultDetail = await sut.GetRunDetailAsync(scope, runId, CancellationToken.None);

        defaultDetail.Should().NotBeNull();
        defaultDetail!.ArtifactBundle.Should().BeSameAs(bundle);
        bundles.Verify(
            b => b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()),
            Times.Once);

        RunDetailDto? withBodies = await sut.GetRunDetailAsync(scope, runId, CancellationToken.None, loadArtifactBodies: true);

        withBodies.Should().NotBeNull();
        bundles.Verify(
            b => b.GetByManifestIdAsync(scope, manifestId, true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(typeof(InMemoryAuthorityQueryService))]
    [InlineData(typeof(DapperAuthorityQueryService))]
    public async Task GetRunDetailAsync_loads_bundle_by_manifest_when_golden_manifest_set_but_bundle_row_id_null(
        Type implementationType)
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId };

        RunRecord run = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ScopeProjectId = projectId,
            RunId = runId,
            ProjectId = "default",
            GoldenManifestId = manifestId,
            ArtifactBundleId = null
        };

        ArtifactBundle bundle = new() { ManifestId = manifestId, BundleId = Guid.NewGuid() };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(run);

        Mock<IContextSnapshotRepository> contextSnapshots = new();
        Mock<IGraphSnapshotRepository> graphSnapshots = new();
        Mock<IFindingsSnapshotRepository> findingsSnapshots = new();
        Mock<IDecisionTraceRepository> traces = new();
        Mock<IGoldenManifestRepository> manifests = new();
        Mock<IArtifactBundleRepository> bundles = new();
        bundles
            .Setup(b =>
                b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);

        Mock<IAgentExecutionTraceRepository> traceRows = CreateTraceRepoStub();

        IAuthorityQueryService sut = CreateQueryService(
            implementationType,
            runs.Object,
            contextSnapshots.Object,
            graphSnapshots.Object,
            findingsSnapshots.Object,
            traces.Object,
            manifests.Object,
            bundles.Object,
            traceRows.Object);

        RunDetailDto? detail = await sut.GetRunDetailAsync(scope, runId, CancellationToken.None);

        detail.Should().NotBeNull();
        detail.ArtifactBundle.Should().BeSameAs(bundle);
        bundles.Verify(
            b => b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(typeof(InMemoryAuthorityQueryService))]
    [InlineData(typeof(DapperAuthorityQueryService))]
    public async Task GetRunDetailAsync_does_not_query_bundle_when_no_golden_manifest(Type implementationType)
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId };

        RunRecord run = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ScopeProjectId = projectId,
            RunId = runId,
            ProjectId = "default",
            GoldenManifestId = null,
            ArtifactBundleId = Guid.NewGuid()
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(run);

        Mock<IContextSnapshotRepository> contextSnapshots = new();
        Mock<IGraphSnapshotRepository> graphSnapshots = new();
        Mock<IFindingsSnapshotRepository> findingsSnapshots = new();
        Mock<IDecisionTraceRepository> traces = new();
        Mock<IGoldenManifestRepository> manifests = new();
        Mock<IArtifactBundleRepository> bundles = new();

        Mock<IAgentExecutionTraceRepository> traceRows = CreateTraceRepoStub();

        IAuthorityQueryService sut = CreateQueryService(
            implementationType,
            runs.Object,
            contextSnapshots.Object,
            graphSnapshots.Object,
            findingsSnapshots.Object,
            traces.Object,
            manifests.Object,
            bundles.Object,
            traceRows.Object);

        RunDetailDto? detail = await sut.GetRunDetailAsync(scope, runId, CancellationToken.None);

        detail.Should().NotBeNull();
        detail.ArtifactBundle.Should().BeNull();
        bundles.Verify(
            b =>
                b.GetByManifestIdAsync(
                    It.IsAny<ScopeContext>(),
                    It.IsAny<Guid>(),
                    It.Is<bool>(static v => v),
                    It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(typeof(InMemoryAuthorityQueryService), true)]
    [InlineData(typeof(DapperAuthorityQueryService), true)]
    [InlineData(typeof(InMemoryAuthorityQueryService), false)]
    [InlineData(typeof(DapperAuthorityQueryService), false)]
    public async Task GetRunDetailForCommittedProjectionAsync_reads_only_bound_evidence_without_artifact_bodies(
        Type implementationType, bool validBinding)
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId };

        RunRecord run = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ScopeProjectId = projectId,
            RunId = runId,
            ProjectId = "default",
            GoldenManifestId = manifestId,
            LegacyRunStatus = "Committed",
        };

        ArtifactBundle bundle = new() { ManifestId = manifestId, BundleId = Guid.NewGuid() };

        ManifestDocument verifiedManifest = new()
        {
            TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = validBinding ? projectId : Guid.NewGuid(),
            RunId = runId, ManifestId = manifestId
        };
        Mock<IRunRepository> runs = new(MockBehavior.Strict);

        Mock<IContextSnapshotRepository> contextSnapshots = new();
        Mock<IGraphSnapshotRepository> graphSnapshots = new();
        Mock<IFindingsSnapshotRepository> findingsSnapshots = new();
        Mock<IDecisionTraceRepository> traces = new();
        Mock<IGoldenManifestRepository> manifests = new();
        Mock<IArtifactBundleRepository> bundles = new();
        bundles
            .Setup(b => b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);

        Mock<IAgentExecutionTraceRepository> traceRows = CreateTraceRepoStub();

        IAuthorityQueryService sut = CreateQueryService(
            implementationType,
            runs.Object,
            contextSnapshots.Object,
            graphSnapshots.Object,
            findingsSnapshots.Object,
            traces.Object,
            manifests.Object,
            bundles.Object,
            traceRows.Object);

        RunDetailDto? detail = await sut.GetRunDetailForCommittedProjectionAsync(scope, run, verifiedManifest, CancellationToken.None);

        if (!validBinding)
        {
            detail.Should().BeNull();
            runs.VerifyNoOtherCalls();
            graphSnapshots.VerifyNoOtherCalls();
            findingsSnapshots.VerifyNoOtherCalls();
            traces.VerifyNoOtherCalls();
            manifests.VerifyNoOtherCalls();
            bundles.VerifyNoOtherCalls();
            return;
        }
        detail.Should().NotBeNull();
        detail!.ArtifactBundle.Should().BeSameAs(bundle);
        detail.GoldenManifest.Should().BeSameAs(verifiedManifest);
        runs.VerifyNoOtherCalls();
        manifests.VerifyNoOtherCalls();
        bundles.Verify(
            b => b.GetByManifestIdAsync(scope, manifestId, false, It.IsAny<CancellationToken>()),
            Times.Once);
        contextSnapshots.Verify(
            r => r.GetByIdAsync(It.IsAny<ReadScopeTriple>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IAgentExecutionTraceRepository> CreateTraceRepoStub()
    {
        Mock<IAgentExecutionTraceRepository> traceRows = new();
        traceRows
            .Setup(r => r.GetDistinctAgentTypesWithLlmResourceFallbackAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        traceRows
            .Setup(r => r.GetDistinctAgentTypesWithLlmResourceFallbackByRunIdsAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns<ScopeContext, IReadOnlyList<string>, CancellationToken>((_, ids, _) =>
            {
                Dictionary<string, IReadOnlyList<string>> map = new(StringComparer.OrdinalIgnoreCase);

                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        map[id.Trim()] = [];
                }

                return Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<string>>>(map);
            });

        return traceRows;
    }

    [Theory]
    [InlineData(typeof(InMemoryAuthorityQueryService), 46, true)]
    [InlineData(typeof(DapperAuthorityQueryService), 47, true)]
    [InlineData(typeof(InMemoryAuthorityQueryService), 47, false)]
    [InlineData(typeof(DapperAuthorityQueryService), 47, false)]
    public async Task Export_detail_reports_coverage_only_for_its_persisted_run_snapshot(
        Type implementationType,
        int measuredEngines,
        bool matchesRun)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        RunRecord run = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId.ToString("D"),
            FindingsSnapshotId = Guid.NewGuid(),
        };
        FindingsSnapshot snapshot = new()
        {
            RunId = matchesRun ? run.RunId : Guid.NewGuid(),
            FindingsSnapshotId = run.FindingsSnapshotId.Value,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings = Enumerable.Range(1, measuredEngines)
                .Select(i => new Finding
                {
                    FindingId = $"export-coverage-{i:D2}",
                    EngineType = $"fixture-engine-{i:D2}",
                })
                .ToList(),
        };
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        runs.Setup(r => r.GetByIdAsync(scope, run.RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);
        Mock<IFindingsSnapshotRepository> findings = new(MockBehavior.Strict);
        findings.Setup(r => r.GetByIdAsync(scope, snapshot.FindingsSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);
        IAuthorityQueryService sut = CreateQueryService(
            implementationType,
            runs.Object,
            Mock.Of<IContextSnapshotRepository>(MockBehavior.Strict),
            Mock.Of<IGraphSnapshotRepository>(MockBehavior.Strict),
            findings.Object,
            Mock.Of<IDecisionTraceRepository>(MockBehavior.Strict),
            Mock.Of<IGoldenManifestRepository>(MockBehavior.Strict),
            Mock.Of<IArtifactBundleRepository>(MockBehavior.Strict),
            Mock.Of<IAgentExecutionTraceRepository>(MockBehavior.Strict));

        RunDetailDto? result = await sut.GetRunDetailForExportAsync(scope, run.RunId, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(matchesRun ? measuredEngines : (int?)null, result.FindingCoverageSummary?.EnginesSucceeded);
        Assert.Same(matchesRun ? snapshot : null, result.FindingsSnapshot);
        findings.Verify(r => r.GetByIdAsync(scope, snapshot.FindingsSnapshotId, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static IAuthorityQueryService CreateQueryService(
        Type implementationType,
        IRunRepository runRepository,
        IContextSnapshotRepository contextSnapshotRepository,
        IGraphSnapshotRepository graphSnapshotRepository,
        IFindingsSnapshotRepository findingsSnapshotRepository,
        IDecisionTraceRepository decisionTraceRepository,
        IGoldenManifestRepository goldenManifestRepository,
        IArtifactBundleRepository artifactBundleRepository,
        IAgentExecutionTraceRepository agentExecutionTraceRepository)
    {
        if (implementationType == typeof(InMemoryAuthorityQueryService))
        {
            return new InMemoryAuthorityQueryService(
                runRepository,
                contextSnapshotRepository,
                graphSnapshotRepository,
                NonCachingGraphSnapshotProjectionCache.Instance,
                findingsSnapshotRepository,
                decisionTraceRepository,
                goldenManifestRepository,
                artifactBundleRepository,
                agentExecutionTraceRepository,
                new NoOpFindingReviewTrailRepository(),
                new NoOpRiskExceptionRepository());
        }


        if (implementationType == typeof(DapperAuthorityQueryService))
        {
            return new DapperAuthorityQueryService(
                runRepository,
                contextSnapshotRepository,
                graphSnapshotRepository,
                NonCachingGraphSnapshotProjectionCache.Instance,
                findingsSnapshotRepository,
                decisionTraceRepository,
                goldenManifestRepository,
                artifactBundleRepository,
                agentExecutionTraceRepository,
                new NoOpFindingReviewTrailRepository(),
                new NoOpRiskExceptionRepository());
        }


        throw new ArgumentException($"Unsupported query service type: {implementationType.Name}",
            nameof(implementationType));
    }
}
