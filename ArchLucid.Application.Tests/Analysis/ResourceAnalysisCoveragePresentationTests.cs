using System.Text.Json;

using ArchLucid.Application.Exports;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ResourceAnalysisCoveragePresentationTests
{
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(new("11111111-1111-4111-8111-111111111111"), new("22222222-2222-4222-8222-222222222222"),
            new("33333333-3333-4333-8333-333333333333")), new("44444444-4444-4444-8444-444444444444"));

    [Fact]
    public void Same_projection_keeps_positive_findings_and_blocks_an_empty_or_favorable_assessment()
    {
        Report report = CreateReport(
        [
            new(new("/known", "Microsoft.Storage/storageAccounts", "observed-storage"), "data-protection",
                State.EvaluatedWithFindings, Reason.VerifiedEvaluation, 1, null),
            new(new("/unknown", "Microsoft.New/preview", "new-service"), null, State.Unsupported,
                Reason.CapabilityUnsupported, null, null),
        ]);
        var detail = ResourceAnalysisCoverageProjection.Create(report)!;
        var snapshot = new FindingsSnapshot
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            CreatedUtc = new(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc),
            ResourceCoverage = detail,
        };

        // The string is also what the persistence JSON readers receive before report reconstruction.
        var recovered = JsonSerializer.Deserialize<FindingsSnapshot>(JsonSerializer.Serialize(snapshot))!;
        var coverage = AuthorityAnalysisCoverage.Evaluate(recovered);
        Assert.Equal("incomplete", coverage.State);
        Assert.False(coverage.CanAssertAbsence);
        Assert.Contains("resource_analysis", coverage.MissingSources);
        Assert.Equal(1, coverage.ResourceCoverage!.Counts["evaluated_with_findings"]);
        Assert.Equal("new-service", coverage.ResourceCoverage.Rows[1].ResourceName);
        Assert.Null(coverage.ResourceCoverage.Rows[1].FindingCount);

        string api = JsonSerializer.Serialize(coverage, JsonSerializerOptions.Web);
        Assert.Contains("\"canAssertAbsence\":false", api, StringComparison.Ordinal);
        Assert.Contains("capability_unsupported", api, StringComparison.Ordinal);
        string export = AnalysisCoverageCopy.Explain(coverage);
        Assert.Contains("observed-storage", export, StringComparison.Ordinal);
        Assert.Contains("capability unsupported", export, StringComparison.Ordinal);
        Assert.Contains("Absence of findings cannot be established", export, StringComparison.Ordinal);
    }

    [Fact]
    public void Legacy_serialization_keeps_detail_unknown_and_verified_clean_is_distinct()
    {
        var historical = new FindingsSnapshot { CreatedUtc = new(2026, 11, 28, 1, 0, 0, DateTimeKind.Utc) };
        var original = JsonSerializer.Serialize(historical);
        Assert.DoesNotContain("ResourceCoverage", original, StringComparison.Ordinal);
        var legacy = AuthorityAnalysisCoverage.Evaluate(historical);
        Assert.Null(legacy.ResourceCoverage);
        Assert.Contains(legacy.Stages, stage => stage.Stage == "resource_analysis" && stage.State == "unknown");

        historical.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;
        historical.ResourceCoverage = ResourceAnalysisCoverageProjection.Create(CreateReport(
            [new(new("/known", "type"), "dimension", State.EvaluatedWithoutFindings, Reason.VerifiedEvaluation, 0, null)]));
        var clean = AuthorityAnalysisCoverage.Evaluate(historical);
        Assert.True(clean.CanAssertAbsence);
        Assert.Equal(0, Assert.Single(clean.ResourceCoverage!.Rows).FindingCount);
    }

    [Fact]
    public void Bounded_display_retains_exact_outcome_counts_and_prioritizes_gaps()
    {
        Cell[] rows = Enumerable.Range(0, ResourceAnalysisCoverageProjection.MaximumVisibleRows)
            .Select(i => new Cell(new($"/r/{i}", "type"), "dimension",
                State.EvaluatedWithoutFindings, Reason.VerifiedEvaluation, 0, null))
            .Append(new(new("/unknown", "Microsoft.New/preview"), null, State.Unsupported,
                Reason.CapabilityUnsupported, null, null)).ToArray();
        var detail = ResourceAnalysisCoverageProjection.Create(CreateReport(rows))!;

        Assert.Equal(1, detail.OmittedRows);
        Assert.Equal(rows.Length, detail.Counts.Values.Sum());
        Assert.Equal("unsupported", detail.Rows[0].State);
        Assert.Null(ResourceAnalysisCoverageProjection.Create(new(null, ResourceAnalysisCoverage.Capture.Unknown, rows, false)));
    }

    [Fact]
    public async Task SecureNow_artifact_requires_exact_scope_snapshot_and_unchanged_bytes()
    {
        var blobs = new InMemoryArtifactBlobStore();
        var store = new SecureNowResourceCoverageArtifact(blobs, NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        var detail = ResourceAnalysisCoverageProjection.Create(CreateReport(
            [new(new("/unknown", "Microsoft.New/preview"), null, State.Unsupported, Reason.CapabilityUnsupported, null, null)]))!;

        string digest = (await store.TryWriteAsync(Scope, detail, TestContextToken()))!;
        Assert.Matches("^[0-9A-F]{64}$", digest);
        Assert.Equal(detail.Rows, (await store.TryReadAsync(Scope, digest, TestContextToken()))!.Rows);

        var other = ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId,
            new("55555555-5555-4555-8555-555555555555")), Scope.SnapshotId);
        Assert.Null(await store.TryReadAsync(other, digest, TestContextToken()));
        Assert.Null(await store.TryReadAsync(Scope, "memory://not-a-digest", TestContextToken()));

        string name = $"analysis-coverage/{Scope.TenantId:N}/{Scope.WorkspaceId:N}/{Scope.ProjectId:N}/{Scope.SnapshotId:N}/{digest}.json";
        await blobs.WriteAsync("artifact-contents", name, "altered", TestContextToken());
        Assert.Null(await store.TryReadAsync(Scope, digest, TestContextToken()));
    }

    [Fact]
    public async Task Disabled_artifact_store_does_not_attempt_to_retain_detail()
    {
        var blobs = new Moq.Mock<IArtifactBlobStore>(Moq.MockBehavior.Strict);
        blobs.SetupGet(store => store.CanWrite).Returns(false);
        var store = new SecureNowResourceCoverageArtifact(blobs.Object, NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        var detail = ResourceAnalysisCoverageProjection.Create(CreateReport(
            [new(new("/known", "type"), "dimension", State.EvaluatedWithoutFindings, Reason.VerifiedEvaluation, 0, null)]))!;

        Assert.Null(await store.TryWriteAsync(Scope, detail, TestContextToken()));
        blobs.VerifyGet(storage => storage.CanWrite, Moq.Times.Once);
        blobs.VerifyNoOtherCalls();
    }

    [Fact]
    public void Canonical_diagram_preserves_observed_link_and_labels_unavailable_topology()
    {
        GraphNode first = Node("first", "Microsoft.New/preview", true);
        GraphNode second = Node("second", "Microsoft.New/preview", true);
        GraphNode known = Node("known", "Microsoft.Storage/storageAccounts", false);
        GraphSnapshot graph = new()
        {
            Nodes = [first, second, known],
            Edges =
            [
                Edge("first", "known", ProvenanceKind.ObservedFact),
                Edge("second", "known", ProvenanceKind.DeterministicInference),
            ],
        };

        var ast = new DiagramAstFromGraphCompiler().Compile(graph, DiagramMode.FullSubscription);
        var connected = Assert.Single(ast.Nodes, node => node.SeedNodeId == first.NodeId);
        var unknown = Assert.Single(ast.Nodes, node => node.SeedNodeId == second.NodeId);
        Assert.Equal(first.Label, connected.Label);
        Assert.Equal("Microsoft.New/preview", connected.ArmResourceType);
        Assert.Equal(InventoryDiagramConnectionState.Connected, connected.ConnectionState);
        Assert.Equal(InventoryDiagramConnectionState.Unknown, unknown.ConnectionState);
        Assert.Contains(unknown.UnresolvedRelationshipDetails, line => line.Contains("not proof", StringComparison.Ordinal));
        Assert.DoesNotContain(ast.Edges, edge => !edge.IsLayoutOnly && edge.FromNodeId == unknown.NodeId);
        Assert.Contains(ast.Edges, edge => !edge.IsLayoutOnly && edge.FromNodeId == connected.NodeId);
        Assert.Equal(2, graph.Edges.Count);
    }

    [Fact]
    public async Task Unsupported_inventory_is_not_clean_in_authority_export_or_securenow_report_download()
    {
        var detail = ResourceAnalysisCoverageProjection.Create(CreateReport(
            [new(new("/unknown", "Microsoft.New/preview", "new-service"), null, State.Unsupported,
                Reason.CapabilityUnsupported, null, null)]))!;
        DateTime now = DateTime.UtcNow;
        var authority = new FindingsSnapshot
        {
            CreatedUtc = now,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            ResourceCoverage = detail,
        };

        Assert.Empty(authority.Findings);
        var coverage = AuthorityAnalysisCoverage.Evaluate(authority);
        Assert.Equal("incomplete", coverage.State);
        Assert.False(coverage.CanAssertAbsence);
        string export = CareerExportCoverageHonestyComposer.FormatMarkdown(new(
            new SponsorReviewCoverageHonestyContext("fnd105-proof", null, true, 0),
            EnginesSucceeded: null, WorkingDesk: false, ClassificationCounts: null, FindingsSnapshot: authority));
        Assert.Contains("Absence of findings cannot be established", export, StringComparison.Ordinal);
        Assert.Contains("capability unsupported", export, StringComparison.Ordinal);

        ScopeContext scope = new() { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId };
        var project = scope.ToProjectScopeKey();
        var capture = new AzureInventorySnapshotRecord
        {
            SnapshotId = Scope.SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId, CapturedUtc = now.AddMinutes(-1),
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m, ContentHashSha256 = new byte[32],
        };
        CancellationToken ct = CancellationToken.None;
        var snapshots = new Moq.Mock<IAzureInventorySnapshotRepository>(Moq.MockBehavior.Strict);
        var paths = new Moq.Mock<ISecurityEvidencePathRepository>(Moq.MockBehavior.Strict);
        var ranks = new Moq.Mock<ISecurityEvidencePathRankRepository>(Moq.MockBehavior.Strict);
        var limits = new Moq.Mock<ISecurityEvidencePathSearchCoverageRepository>(Moq.MockBehavior.Strict);
        var jobs = new Moq.Mock<ISecureNowAnalysisRecoveryJobs>(Moq.MockBehavior.Strict);
        var checkpoints = new Moq.Mock<IAnalysisRecoveryRepository>(Moq.MockBehavior.Strict);
        snapshots.Setup(x => x.TryGetBySnapshotIdAsync(scope, capture.SnapshotId, ct)).ReturnsAsync(capture);
        paths.Setup(x => x.ListBySnapshotAsync(Scope, ct)).ReturnsAsync([]);
        paths.Setup(x => x.ListHopEdgeTypesBySnapshotAsync(Scope, ct)).ReturnsAsync([]);
        paths.Setup(x => x.ListWithHopsBySnapshotAsync(Scope, ct)).ReturnsAsync([]);
        ranks.Setup(x => x.ListBySnapshotAsync(Scope, ct)).ReturnsAsync([]);
        limits.Setup(x => x.ListBySnapshotAsync(scope, capture.SnapshotId, ct)).ReturnsAsync([]);
        var artifacts = new SecureNowResourceCoverageArtifact(new InMemoryArtifactBlobStore(),
            NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        string digest = Assert.IsType<string>(await artifacts.TryWriteAsync(Scope, detail, ct));
        // Only the path/witness dependencies are used by this report-only flow.
        var dependencies = new SecureNowDependencyInputs(null!, snapshots.Object, paths.Object, limits.Object,
            null!, ranks.Object, null!, checkpoints.Object, null!, TimeProvider.System);
        string version = new('b', 64);
        var receipt = await dependencies.CreateReceiptAsync(scope, capture, version, 24, complete: true, ct);
        Assert.NotNull(receipt);
        var reference = JsonSerializer.Serialize(receipt with
        {
            ResourceAnalysisCoverageIncomplete = true,
            ResourceAnalysisCoverageDigest = digest,
            ResourceAnalysisCoverageModuleBuildId = FourRealityDriftResourceCoverage.ModuleBuildId,
        });
        jobs.Setup(x => x.TryGetAsync(project, capture.SnapshotId, ct)).ReturnsAsync(
            new SecureNowAnalysisRecoveryJob { Outcome = "succeeded", InputVersion = version });
        checkpoints.Setup(x => x.ReadAsync(new AnalysisRecoveryStageKey(project, "securenow", capture.SnapshotId, "job"), ct))
            .ReturnsAsync(new AnalysisRecoveryClaim { State = "succeeded", Attempts = 2, InputVersion = version, ResultReference = reference });
        var query = new SecurityEvidencePathReportQueryService(snapshots.Object, paths.Object, ranks.Object, limits.Object,
            new Moq.Mock<ISecurityEvidencePathExplanationRepository>(Moq.MockBehavior.Strict).Object, jobs.Object,
            checkpoints.Object, dependencies, coverageArtifact: artifacts);

        var report = await query.TryGetReportAsync(scope, capture.SnapshotId, ct);
        Assert.NotNull(report);
        Assert.Empty(report.VulnerableAttackPaths);
        var reportedCoverage = Assert.IsType<AnalysisCoverageSummary>(report.AnalysisCoverage);
        Assert.Equal("recovered", reportedCoverage.Recovery);
        Assert.Equal("incomplete", reportedCoverage.State);
        Assert.False(reportedCoverage.CanAssertAbsence);
        var unsupported = Assert.Single(reportedCoverage.ResourceCoverage!.Rows);
        Assert.Equal("unsupported", unsupported.State);
        Assert.Null(unsupported.FindingCount);
        using JsonDocument download = JsonDocument.Parse(JsonSerializer.Serialize(report, JsonSerializerOptions.Web));
        JsonElement downloadedCoverage = download.RootElement.GetProperty("analysisCoverage");
        Assert.False(downloadedCoverage.GetProperty("canAssertAbsence").GetBoolean());
        Assert.Equal("unsupported", downloadedCoverage.GetProperty("resourceCoverage").GetProperty("rows")[0]
            .GetProperty("state").GetString());
    }

    private static CancellationToken TestContextToken() => CancellationToken.None;

    private static Report CreateReport(IReadOnlyList<Cell> rows) =>
        new(new(Scope, new string('a', 64)), ResourceAnalysisCoverage.Capture.Complete, rows, true);

    private static GraphNode Node(string name, string type, bool unrecognized)
    {
        string id = $"/subscriptions/s/resourceGroups/r/providers/{type}/{name}";
        GraphNode node = new()
        {
            NodeId = name, NodeType = GraphNodeTypes.TopologyResource, Label = name, Category = GraphTopologyCategories.Compute,
            SourceId = id, Properties = new() { ["arm.id"] = id, ["arm.type"] = type },
        };

        if (unrecognized)
            node.Properties[InventoryDiagramOrphanedStatePropertyKeys.UnrecognizedInventoryType] = "true";

        return node;
    }

    private static GraphEdge Edge(string from, string to, ProvenanceKind provenance) => new()
    {
        FromNodeId = from, ToNodeId = to, EdgeType = GraphEdgeTypes.ConnectsTo, ProvenanceKind = provenance.ToString(),
    };
}
