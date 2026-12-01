using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;

using Judge = ArchLucid.Decisioning.Findings.EvidenceBoundFindingDeduplication;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceBoundFindingDeduplicationTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Exact_payload_and_verified_evidence_are_classified_without_editing_either_source()
    {
        var left = Source("a");
        var right = Source("b");
        left.Finding.IsMuted = true;

        Assert.Equal(Judge.Disposition.ExactDuplicate, Judge.Assess(Scope, left, right));
        Assert.True(left.Finding.IsMuted);
        Assert.False(right.Finding.IsMuted);
        Assert.Equal("a", left.Finding.FindingId);
        Assert.Equal("b", right.Finding.FindingId);
        Assert.Equal(new[] { "ref:original" }, right.Finding.EvidenceRefs);
    }

    [Theory]
    [InlineData("asset")]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("missing-citation")]
    [InlineData("unresolved-citation")]
    [InlineData("snapshot")]
    public void Scope_and_source_must_be_verified_before_any_similarity_is_considered(string mismatch)
    {
        var left = Source("a");
        var right = Source("b");
        right = mismatch switch
        {
            "asset" => right with { AssetKey = "other-asset" },
            "tenant" => right with { Project = ProjectScopeKey.Create(Guid.NewGuid(), Scope.WorkspaceId, Scope.ProjectId) },
            "workspace" => right with { Project = ProjectScopeKey.Create(Scope.TenantId, Guid.NewGuid(), Scope.ProjectId) },
            "project" => right with { Project = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid()) },
            "missing-citation" => right with { ResolvedEvidenceRefs = [] },
            "unresolved-citation" => right with { ResolvedEvidenceRefs = ["fake"] },
            _ => right with { SnapshotId = Guid.Empty },
        };

        Assert.Equal(Judge.Disposition.NotComparable, Judge.Assess(Scope, left, right, Proposal(left, right)));
    }

    [Fact]
    public void Conflicting_remediation_on_same_evidence_requires_review_without_transfer_or_merge()
    {
        var left = Source("a");
        var right = Source("b");
        right.Finding.RecommendedActions = ["Preserve the current rule"];

        Assert.Equal(Judge.Disposition.HumanReviewRequired, Judge.Assess(Scope, left, right));
        Assert.Equal("Restrict the rule", Assert.Single(left.Finding.RecommendedActions));
        Assert.Equal("Preserve the current rule", Assert.Single(right.Finding.RecommendedActions));
    }

    [Fact]
    public void Semantic_suggestion_needs_exact_pair_identity_and_citations_on_each_side()
    {
        var left = Source("a");
        var right = Source("b");
        right.Finding.Title = "Alternate description";
        var proposal = Proposal(left, right);

        Assert.Equal(Judge.Disposition.NoMatch, Judge.Assess(Scope, left, right));
        Assert.Equal(Judge.Disposition.HumanReviewRequired, Judge.Assess(Scope, left, right, proposal));
        Assert.Equal(Judge.Disposition.NoMatch, Judge.Assess(Scope, left, right, proposal with { RightFindingId = "wrong" }));
        Assert.Equal(Judge.Disposition.NoMatch, Judge.Assess(Scope, left, right, proposal with { LeftSnapshotId = Guid.NewGuid() }));
        Assert.Equal(Judge.Disposition.NoMatch, Judge.Assess(Scope, left, right, proposal with { RightCitations = ["forged"] }));
        Assert.Equal(Judge.Disposition.NoMatch, Judge.Assess(Scope, left, right, proposal with { LeftCitations = [] }));
    }

    private static Judge.Source Source(string id) => new(Scope, "asset:verified", Guid.NewGuid(), new Finding
    {
        FindingId = id,
        FindingType = "Control",
        PolicyRuleId = "rule/1",
        Category = "Security",
        Title = "Overbroad rule",
        Rationale = "Scope is broader than required",
        EvidenceRefs = ["ref:original"],
        RecommendedActions = ["Restrict the rule"],
    }, ["ref:original"]);

    private static Judge.Proposal Proposal(Judge.Source left, Judge.Source right) =>
        new(left.SnapshotId, left.Finding.FindingId, ["ref:original"],
            right.SnapshotId, right.Finding.FindingId, ["ref:original"]);
}
