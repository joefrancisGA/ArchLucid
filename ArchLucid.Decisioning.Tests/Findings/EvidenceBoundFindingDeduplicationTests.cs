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

    [Fact]
    public void Labelled_preview_cohort_compares_useful_reviews_with_noisy_referrals()
    {
        var exact = Source("exact");
        var original = Source("original");
        var conflicting = Source("conflicting");
        conflicting.Finding.RecommendedActions = ["Retain and monitor"];
        var reworded = Source("reworded");
        reworded.Finding.Title = "Rule applies to more resources than intended";
        var unrelated = Source("unrelated");
        unrelated.Finding.Title = "Logging retention is shorter than required";
        var foreignAsset = Source("foreign") with { AssetKey = "another-verified-asset" };
        var badCitation = Source("bad-citation");
        badCitation.Finding.Title = "Different wording, unsupported reference";

        // Independent labels answer one operator question: would seeing this pair
        // together help decide whether to keep separate findings? They are not key labels.
        var cases = new (string Label, Judge.Source Right, Judge.Proposal Suggestion,
            bool UsefulReview, Judge.Disposition Baseline, Judge.Disposition Preview)[]
        {
            ("exact duplicate; no human decision needed", exact, Proposal(original, exact),
                false, Judge.Disposition.ExactDuplicate, Judge.Disposition.ExactDuplicate),
            ("conflicting recommendations need review", conflicting, Proposal(original, conflicting),
                true, Judge.Disposition.HumanReviewRequired, Judge.Disposition.HumanReviewRequired),
            ("same control, reworded and evidence-bound", reworded, Proposal(original, reworded),
                true, Judge.Disposition.NoMatch, Judge.Disposition.HumanReviewRequired),
            ("different defect on same asset", unrelated, Proposal(original, unrelated),
                false, Judge.Disposition.NoMatch, Judge.Disposition.HumanReviewRequired),
            ("different asset", foreignAsset, Proposal(original, foreignAsset),
                false, Judge.Disposition.NotComparable, Judge.Disposition.NotComparable),
            ("proposal lacks bound evidence", badCitation, Proposal(original, badCitation) with { RightCitations = ["fixture-unbound"] },
                false, Judge.Disposition.NoMatch, Judge.Disposition.NoMatch),
        };

        int baselineHelpful = 0, previewHelpful = 0, baselineNoisy = 0, previewNoisy = 0;
        foreach (var row in cases)
        {
            string id = row.Right.Finding.FindingId;
            var baseline = Judge.Assess(Scope, original, row.Right);
            var preview = Judge.Assess(Scope, original, row.Right, row.Suggestion);
            Assert.True(baseline == row.Baseline && preview == row.Preview,
                $"{row.Label}: baseline={baseline}, preview={preview}");
            baselineHelpful += row.UsefulReview && baseline == Judge.Disposition.HumanReviewRequired ? 1 : 0;
            previewHelpful += row.UsefulReview && preview == Judge.Disposition.HumanReviewRequired ? 1 : 0;
            baselineNoisy += !row.UsefulReview && baseline == Judge.Disposition.HumanReviewRequired ? 1 : 0;
            previewNoisy += !row.UsefulReview && preview == Judge.Disposition.HumanReviewRequired ? 1 : 0;
            Assert.Equal(id, row.Right.Finding.FindingId);
            Assert.False(row.Right.Finding.IsMuted);
            Assert.Single(row.Right.Finding.EvidenceRefs);
        }

        Assert.Equal((1, 2, 0, 1), (baselineHelpful, previewHelpful, baselineNoisy, previewNoisy));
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
