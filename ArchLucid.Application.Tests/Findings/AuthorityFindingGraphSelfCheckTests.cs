using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;

using Xunit;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityFindingGraphSelfCheckTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("unique", VerificationEvidenceOutcome.Supported)]
    [InlineData("missing", VerificationEvidenceOutcome.Untestable)]
    [InlineData("duplicate", VerificationEvidenceOutcome.Untestable)]
    public void Publication_records_real_graph_reference_check_without_independent_or_human_authority(
        string scenario, VerificationEvidenceOutcome expected)
    {
        var (scope, snapshot, graph, finding) = Fixture();
        graph.Nodes = scenario switch
        {
            "unique" => [new() { NodeId = "service" }],
            "duplicate" => [new() { NodeId = "service" }, new() { NodeId = "service" }],
            _ => [],
        };

        AuthorityFindingGraphSelfCheck.Record(scope, snapshot.RunId, snapshot, graph, Now);

        var report = new FindingVerificationReportRecord
        {
            ReportId = Guid.NewGuid(), TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId, RunId = snapshot.RunId,
            SourceManifestHash = "sealed-manifest", SourceFindingsSnapshotId = snapshot.FindingsSnapshotId,
            ReportHash = "retained-report", TriggeredByUserId = "synthetic", CreatedUtc = Now.UtcDateTime, Results = [],
        };
        var receipt = Assert.Single(FindingVerificationReportProvenance.CollectForReport(
            scope, report, finding, Now.UtcDateTime, null));
        Assert.Equal(VerificationMethodKind.SelfCheck, receipt.Method);
        Assert.Equal(VerificationIndependenceKind.SameGenerator, receipt.Independence);
        Assert.Equal(expected, receipt.Outcome);
        Assert.Equal(AuthorityFindingGraphSelfCheck.Version, receipt.VerifierVersion);
        Assert.Equal(graph.GraphSnapshotId, receipt.EvidenceSnapshotId);
        Assert.Equal(snapshot.FindingsSnapshotId, receipt.SourceSnapshotId);
        Assert.Equal(Now.UtcDateTime, receipt.CapturedUtc);
        Assert.Null(receipt.EvidenceRowId);
        Assert.Contains("Self-check (not independent)", FindingVerificationReportProvenance.Format(receipt));
    }

    [Theory]
    [InlineData("scope")]
    [InlineData("run")]
    [InlineData("graph")]
    [InlineData("duplicate-subject")]
    [InlineData("no-references")]
    public void Unbound_or_ambiguous_publication_does_not_write_a_receipt(string scenario)
    {
        var (scope, snapshot, graph, finding) = Fixture();

        if (scenario == "scope")
            scope = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId };

        if (scenario == "run") graph.RunId = Guid.NewGuid();

        if (scenario == "graph") graph.GraphSnapshotId = Guid.NewGuid();

        if (scenario == "duplicate-subject") snapshot.ChecklistCoverage = [new() { FindingId = "FINDING" }];

        if (scenario == "no-references") finding.RelatedNodeIds = [];

        AuthorityFindingGraphSelfCheck.Record(scope, snapshot.RunId, snapshot, graph, Now);

        Assert.DoesNotContain(FindingPropertyKeys.VerificationProvenanceV1, finding.Properties.Keys);
    }

    private static (ScopeContext, FindingsSnapshot, GraphSnapshot, Finding) Fixture()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        GraphSnapshot graph = new()
        {
            GraphSnapshotId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid(), RunId = Guid.NewGuid(),
            Nodes = [new() { NodeId = "service" }],
        };
        Finding finding = new() { FindingId = "finding", RelatedNodeIds = ["service"] };
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(), RunId = graph.RunId, ContextSnapshotId = graph.ContextSnapshotId,
            GraphSnapshotId = graph.GraphSnapshotId, Findings = [finding],
        };
        return (scope, snapshot, graph, finding);
    }
}
