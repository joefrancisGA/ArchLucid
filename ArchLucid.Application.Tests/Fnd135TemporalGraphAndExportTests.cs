using ArchLucid.Application.Architecture;
using ArchLucid.Application.Exports;
using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Integrations;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using Moq;

namespace ArchLucid.Application.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd135TemporalGraphAndExportTests
{
    private readonly Guid run = Guid.NewGuid();
    private readonly Guid snapshotId = Guid.NewGuid();
    private readonly ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };

    [Fact]
    public async Task Recollection_exhaustion_cannot_restore_a_conclusion_in_graph_or_markdown()
    {
        var project = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        var scopedSnapshot = ProjectSnapshotScopeKey.Create(project, snapshotId);
        var clock = new FixedClock();
        var requested = new TemporalEvidence.Requirement(Guid.NewGuid(), "control");
        int observedAttempts = 0;
        var result = await TemporalRecollectionRunner.RecollectAsync(scopedSnapshot, [requested], [], 3,
            clock.GetUtcNow().AddMinutes(1), clock, (key, requirement, ct) =>
            {
                Assert.Equal(scopedSnapshot, key);
                Assert.Equal(requested, requirement);
                ct.ThrowIfCancellationRequested();
                observedAttempts++;
                return Task.FromResult(new TemporalRecollectionRunner.Refresh(
                    TemporalRecollectionRunner.ReadStatus.Unavailable, null, null, null, null, null));
            });

        Assert.Equal(3, observedAttempts);
        Assert.Equal(3, result.Attempts);
        Assert.Equal("recollection-attempts-exhausted", result.Disposition);
        Assert.Equal(TemporalEvidence.Outcome.Unknown, result.Assessment.Status);
        var held = RetainedFinding();
        TemporalConclusionGate.MarkConclusiveFinding(held, result.Assessment);
        Assert.Equal("unknown", held.Properties["Evidence.TemporalConclusionHold.v1"]);
        var graph = Assert.IsType<ArchitectureRunProvenanceGraph>(await BuildGraph(RuntimeSnapshot(held)));
        var node = Assert.Single(graph.Nodes, n => string.Equals(n.ReferenceId, "held", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Finding needs review", node.Name);
        Assert.Equal("unknown", node.Metadata["temporalConclusionHold"]);
        Assert.Contains(graph.TraceabilityGaps, gap => gap.Contains("insufficient timing", StringComparison.Ordinal));
        Assert.Equal("Unmarked claim", Assert.Single(graph.Nodes, n => n.ReferenceId == "ordinary").Name);

        string output = CareerExportSemanticSupportBandMarkdownFormatter.FormatMarkdown([held]);
        Assert.Contains("insufficient timing evidence", output);
        Assert.DoesNotContain("Supported:", output);
        Assert.Equal(FindingSemanticSupportBand.Supported, held.SemanticSupportBand);
    }

    [Fact]
    public async Task Provenance_rejects_a_snapshot_from_another_run()
    {
        var snapshot = RuntimeSnapshot(RetainedFinding());
        snapshot.RunId = Guid.NewGuid();
        await Assert.ThrowsAsync<ConflictException>(() => BuildGraph(snapshot));
    }

    [Fact]
    public async Task Native_itsm_never_calls_the_connector_for_a_retained_hold()
    {
        var reader = new Mock<IFindingInspectReadRepository>(MockBehavior.Strict);
        reader.Setup(x => x.GetInspectAsync(scope, "held", It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(new FindingInspectResponse { FindingId = "held", RunId = run, TemporalConclusionHold = "unknown" });
        var connector = new Mock<IExternalTicketConnector>(MockBehavior.Strict);
        var registry = new Mock<IExternalTicketConnectorRegistry>(MockBehavior.Strict);
        registry.Setup(x => x.GetRequired(ItsmOutboundIssueProvider.Jira)).Returns(connector.Object);
        var authority = new Mock<IAuthorityQueryService>(MockBehavior.Strict);
        authority.Setup(x => x.GetRunDetailForManifestCompareAsync(scope, run, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                GoldenManifest = new ManifestDocument { ManifestHash = "fixture-seal", FindingsSnapshotId = snapshotId },
            });
        var hashes = new Mock<IManifestHashService>();
        hashes.Setup(x => x.ComputeHash(It.IsAny<ManifestDocument>())).Returns("fixture-seal");
        var correlations = new Mock<IItsmFindingCorrelationRepository>(MockBehavior.Strict);
        var settings = new Mock<ITenantItsmOutboundSettingsRepository>(MockBehavior.Strict);
        var svc = new ItsmOutboundIssueCreationService(reader.Object, correlations.Object, settings.Object,
            registry.Object, authority.Object, hashes.Object);
        var result = await svc.TryCreateForFindingAsync(ItsmOutboundIssueProvider.Jira, scope, "held", default);
        Assert.Equal(ItsmOutboundCreateTerminalKind.NotDecisionGrade, result.Kind);
        Assert.Contains("insufficient evidence timing", result.UserMessage);
        connector.VerifyNoOtherCalls();
        correlations.VerifyNoOtherCalls();
        settings.VerifyNoOtherCalls();
    }

    private async Task<ArchitectureRunProvenanceGraph?> BuildGraph(FindingsSnapshot snapshot)
    {
        string id = run.ToString("D");
        var details = new Mock<IRunDetailQueryService>();
        details.Setup(x => x.GetRunDetailAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureRunDetail
            {
                Run = new ArchitectureRun { RunId = id, RequestId = "request", FindingsSnapshotId = snapshotId },
                Results = [new AgentResult { RunId = id, ResultId = "result", Findings = [
                    new ArchitectureFinding { FindingId = "HELD", Message = "Unsupported old verdict" },
                    new ArchitectureFinding { FindingId = "ordinary", Message = "Unmarked claim" },
                ] }],
            });
        var snapshots = new Mock<IFindingsSnapshotRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.GetByIdAsync(scope, snapshotId, It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        var scopes = new Mock<IScopeContextProvider>();
        scopes.Setup(x => x.GetCurrentScope()).Returns(scope);
        var decisions = new Mock<IDecisionNodeRepository>();
        decisions.Setup(x => x.GetByRunIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var service = new ArchitectureRunProvenanceService(details.Object, Mock.Of<IArchitectureRequestRepository>(),
            Mock.Of<IEvidenceBundleRepository>(), decisions.Object, snapshots.Object, scopes.Object);
        return await service.GetProvenanceAsync(id);
    }

    private FindingsSnapshot RuntimeSnapshot(Finding finding) =>
        new() { RunId = run, FindingsSnapshotId = snapshotId, Findings = [finding] };

    private static Finding RetainedFinding() => new()
    {
        FindingId = "held", Classification = FindingClassification.DecisionGradeFinding,
        SemanticSupportBand = FindingSemanticSupportBand.Supported,
    };

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }
}
