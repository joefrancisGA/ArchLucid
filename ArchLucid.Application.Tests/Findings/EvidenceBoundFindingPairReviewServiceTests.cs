using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Moq;

using Judge = ArchLucid.Decisioning.Findings.EvidenceBoundFindingDeduplication;
using Selection = ArchLucid.Application.Findings.EvidenceBoundFindingPairReviewService.Selection;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceBoundFindingPairReviewServiceTests
{
    private const string ArmId =
        "/subscriptions/33333333-3333-3333-3333-333333333333/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/one";

    [Theory]
    [InlineData("same observation on another run", Judge.Disposition.ExactDuplicate, Judge.Disposition.ExactDuplicate)]
    [InlineData("conflicting recommendation", Judge.Disposition.HumanReviewRequired, Judge.Disposition.HumanReviewRequired)]
    [InlineData("legitimate lexical variant", Judge.Disposition.NoMatch, Judge.Disposition.HumanReviewRequired)]
    [InlineData("invented citation", Judge.Disposition.NoMatch, Judge.Disposition.NoMatch)]
    [InlineData("wrong snapshot in proposal", Judge.Disposition.NoMatch, Judge.Disposition.NoMatch)]
    [InlineData("valid citations on different assets", Judge.Disposition.NotComparable, Judge.Disposition.NotComparable)]
    public async Task Sealed_pair_cohort_preserves_baseline_and_only_promotes_to_review(
        string label, Judge.Disposition baseline, Judge.Disposition withProposal)
    {
        using CancellationTokenSource cancellation = new();
        Harness h = new(cancellation.Token);
        RunDetailDto left = h.NewRun("left");
        RunDetailDto right = h.NewRun("right", label == "valid citations on different assets" ? ArmId + "other" : ArmId);
        Finding rightFinding = Assert.Single(right.FindingsSnapshot!.Findings);

        if (label == "conflicting recommendation")
            rightFinding.RecommendedActions = ["Leave the rule in place"];
        else if (label is "legitimate lexical variant" or "invented citation" or "wrong snapshot in proposal")
            rightFinding.Title = "The endpoint is reachable from the internet";

        Guid rightAsset = label == "valid citations on different assets" ? Guid.NewGuid() : h.Asset;
        Selection l = Select(left, h.Asset);
        Selection r = Select(right, rightAsset);
        h.Allow(l.RunId);
        h.Allow(r.RunId);
        h.AddSeal(left);
        h.AddSeal(right);
        h.AddProjection(left);
        h.AddProjection(right);
        h.MapAsset(h.Asset, ArmId);
        h.MapAsset(rightAsset, Assert.Single(rightFinding.EvidenceRefs));
        Judge.Proposal proposal = new(
            l.FindingsSnapshotId, l.FindingId, [ArmId],
            label == "wrong snapshot in proposal" ? Guid.NewGuid() : r.FindingsSnapshotId, r.FindingId,
            label == "invented citation" ? ["unrelated"] : rightFinding.EvidenceRefs);
        string[] originalActions = rightFinding.RecommendedActions.ToArray();

        Assert.Equal<Judge.Disposition?>(baseline, await h.Service.ReviewAsync(h.Scope, l, r, null, h.Ct));
        Assert.Equal<Judge.Disposition?>(withProposal, await h.Service.ReviewWithDecisioningProposalAsync(h.Scope, l, r, proposal, h.Ct));
        Assert.Equal(originalActions, rightFinding.RecommendedActions);
        Assert.Equal(["grant", "grant", "seal", "seal", "payload", "payload", "asset", "asset"], h.Order.Take(8));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_denied_grant_prevents_all_evidence_reads(bool denySecond)
    {
        Harness h = new();
        Selection left = Select(h.NewRun("left"), h.Asset);
        Selection right = Select(h.NewRun("right"), h.Asset);
        h.Allow(left.RunId, denySecond);

        if (denySecond)
            h.Allow(right.RunId, false);

        Assert.Null(await h.Service.ReviewAsync(h.Scope, left, right, null, h.Ct));
        h.Reader.VerifyNoOtherCalls();
        h.Identities.VerifyNoOtherCalls();
        Assert.Equal(denySecond ? 2 : 1, h.Order.Count);
    }

    [Theory]
    [InlineData("missing header")]
    [InlineData("other scope")]
    [InlineData("wrong snapshot")]
    [InlineData("wrong context anchor")]
    [InlineData("tampered seal")]
    public async Task Invalid_second_run_anchor_prevents_hydration_of_both_runs(string fault)
    {
        Harness h = new();
        RunDetailDto left = h.NewRun("left");
        RunDetailDto right = h.NewRun("right");
        Selection l = Select(left, h.Asset);
        Selection r = Select(right, h.Asset);
        h.Allow(l.RunId);
        h.Allow(r.RunId);
        h.AddSeal(left);

        if (fault == "other scope")
            right.Run.ScopeProjectId = Guid.NewGuid();
        else if (fault == "wrong snapshot")
            r = r with { FindingsSnapshotId = Guid.NewGuid() };
        else if (fault == "wrong context anchor")
            right.GoldenManifest!.ContextSnapshotId = Guid.NewGuid();
        else if (fault == "tampered seal")
            right.GoldenManifest!.ManifestHash = "not-the-canonical-hash";
        h.AddSeal(right, fault == "missing header");

        if (fault == "tampered seal")
            await Assert.ThrowsAsync<ConflictException>(() => h.Service.ReviewAsync(h.Scope, l, r, null, h.Ct));
        else
            Assert.Null(await h.Service.ReviewAsync(h.Scope, l, r, null, h.Ct));

        Assert.Equal(["grant", "grant", "seal", "seal"], h.Order);
        h.Identities.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("graph from another run", null)]
    [InlineData("findings from another graph", null)]
    [InlineData("findings from another context", null)]
    [InlineData("header only", null)]
    [InlineData("duplicate finding ID", Judge.Disposition.NotComparable)]
    [InlineData("ambiguous graph node", Judge.Disposition.NotComparable)]
    [InlineData("multiple related nodes", Judge.Disposition.NotComparable)]
    [InlineData("unbound citation", Judge.Disposition.NotComparable)]
    [InlineData("unrelated directory asset", Judge.Disposition.NotComparable)]
    [InlineData("directory outside scope", Judge.Disposition.NotComparable)]
    public async Task Hydrated_and_resolved_evidence_must_match_its_own_pins(string fault, Judge.Disposition? expected)
    {
        Harness h = new();
        RunDetailDto left = h.NewRun("left");
        RunDetailDto right = h.NewRun("right");
        FindingsSnapshot findings = right.FindingsSnapshot!;
        GraphSnapshot graph = right.GraphSnapshot!;
        Finding finding = Assert.Single(findings.Findings);
        Selection l = Select(left, h.Asset);
        Selection r = Select(right, Guid.NewGuid());
        h.Allow(l.RunId);
        h.Allow(r.RunId);
        h.AddSeal(left);
        h.AddSeal(right);
        h.AddProjection(left);
        h.AddProjection(right);
        switch (fault)
        {
            case "graph from another run": graph.RunId = Guid.NewGuid(); break;
            case "findings from another graph": findings.GraphSnapshotId = Guid.NewGuid(); break;
            case "findings from another context": findings.ContextSnapshotId = Guid.NewGuid(); break;
            case "header only": findings.CoverageOutputUnavailable = true; break;
            case "duplicate finding ID": findings.Findings.Add(finding); break;
            case "ambiguous graph node": graph.Nodes.Add(graph.Nodes[0]); break;
            case "multiple related nodes": finding.RelatedNodeIds.Add("other"); break;
            case "unbound citation": finding.EvidenceRefs = [ArmId + "other"]; break;
            case "unrelated directory asset": h.MapAsset(r.CloudResourceId, ArmId + "other"); break;
            case "directory outside scope": h.MapAsset(r.CloudResourceId, ArmId, Guid.NewGuid()); break;
        }

        if (expected is not null)
            h.MapAsset(h.Asset, ArmId);

        Assert.Equal(expected, await h.Service.ReviewAsync(h.Scope, l, r, null, h.Ct));
    }

    [Fact]
    public async Task Same_run_checks_one_current_grant_and_one_pin_and_never_matches_the_same_finding()
    {
        Harness h = new();
        RunDetailDto run = h.NewRun("one");
        Selection selection = Select(run, h.Asset);
        h.Allow(selection.RunId);
        h.AddSeal(run);
        h.AddProjection(run);
        h.MapAsset(h.Asset, ArmId);

        Assert.Equal<Judge.Disposition?>(Judge.Disposition.NotComparable,
            await h.Service.ReviewAsync(h.Scope, selection, selection, null, h.Ct));
        Assert.Equal(["grant", "seal", "payload", "asset", "asset"], h.Order);
    }

    [Fact]
    public async Task Canceled_request_never_checks_grants_or_reads_evidence()
    {
        Harness h = new(new CancellationToken(canceled: true));
        Selection selection = Select(h.NewRun("one"), h.Asset);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            h.Service.ReviewAsync(h.Scope, selection, selection, null, h.Ct));
        Assert.Empty(h.Order);
    }

    private static Selection Select(RunDetailDto detail, Guid asset) => new(
        detail.Run.RunId, detail.FindingsSnapshot!.FindingsSnapshotId,
        Assert.Single(detail.FindingsSnapshot.Findings).FindingId, asset);

    private sealed class Harness(CancellationToken ct = default)
    {
        private readonly Mock<IInfraEvidenceRunReadAccess> access = new(MockBehavior.Strict);
        private readonly ManifestHashService hash = new();

        public CancellationToken Ct => ct;
        public ScopeContext Scope { get; } =
            new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        public Guid Asset { get; } = Guid.NewGuid();
        public List<string> Order { get; } = [];
        public Mock<IAuthorityQueryService> Reader { get; } = new(MockBehavior.Strict);
        public Mock<ICloudResourceIdentityDirectory> Identities { get; } = new(MockBehavior.Strict);
        public EvidenceBoundFindingPairReviewService Service => new(access.Object, Reader.Object, hash, Identities.Object);

        public void Allow(Guid run, bool allowed = true) =>
            access.Setup(a => a.CanReadRunAsync(Scope, run, Ct)).Callback(() => Order.Add("grant")).ReturnsAsync(allowed);

        public void AddSeal(RunDetailDto detail, bool missing = false) =>
            Reader.Setup(r => r.GetRunDetailForManifestCompareAsync(Scope, detail.Run.RunId, Ct))
                .Callback(() => Order.Add("seal"))
                .ReturnsAsync(missing ? null : new RunDetailDto { Run = detail.Run, GoldenManifest = detail.GoldenManifest });

        public void AddProjection(RunDetailDto detail) =>
            Reader.Setup(r => r.GetRunDetailForCommittedProjectionAsync(Scope, detail.Run, detail.GoldenManifest!, Ct))
                .Callback(() => Order.Add("payload")).ReturnsAsync(detail);

        public void MapAsset(Guid id, string source, Guid? project = null) =>
            Identities.Setup(d => d.TryGetByCloudResourceIdInScopeAsync(Scope, id, Ct))
                .Callback(() => Order.Add("asset"))
                .ReturnsAsync(new CloudResourceIdentityRecord
                {
                    CloudResourceId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                    ProjectId = project ?? Scope.ProjectId, Provider = CloudProvider.Azure,
                    ExternalResourceIdNormalized = ArmResourceIdNormalizer.Normalize(source),
                });

        public RunDetailDto NewRun(string findingId, string source = ArmId)
        {
            ManifestDocument manifest = new()
            {
                TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
                RunId = Guid.NewGuid(), ManifestId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid(),
                GraphSnapshotId = Guid.NewGuid(), FindingsSnapshotId = Guid.NewGuid(), DecisionTraceId = Guid.NewGuid(),
            };
            manifest.ManifestHash = hash.ComputeHash(manifest);
            return new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = manifest.RunId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                    ScopeProjectId = Scope.ProjectId, LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                    GoldenManifestId = manifest.ManifestId, ContextSnapshotId = manifest.ContextSnapshotId,
                    GraphSnapshotId = manifest.GraphSnapshotId, FindingsSnapshotId = manifest.FindingsSnapshotId,
                    DecisionTraceId = manifest.DecisionTraceId,
                },
                GoldenManifest = manifest,
                GraphSnapshot = new GraphSnapshot
                {
                    RunId = manifest.RunId, GraphSnapshotId = manifest.GraphSnapshotId, ContextSnapshotId = manifest.ContextSnapshotId,
                    Nodes = [new GraphNode { NodeId = "storage", SourceId = source }],
                },
                FindingsSnapshot = new FindingsSnapshot
                {
                    RunId = manifest.RunId, FindingsSnapshotId = manifest.FindingsSnapshotId,
                    ContextSnapshotId = manifest.ContextSnapshotId, GraphSnapshotId = manifest.GraphSnapshotId,
                    GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
                    Findings =
                    [
                        new Finding
                        {
                            FindingId = findingId, FindingType = "Control", Category = "Security",
                            PolicyRuleId = "rule/1", Title = "Public access is enabled",
                            Rationale = "The service accepts public connections", RelatedNodeIds = ["storage"],
                            EvidenceRefs = [source], RecommendedActions = ["Restrict the rule"],
                        },
                    ],
                },
            };
        }
    }
}
