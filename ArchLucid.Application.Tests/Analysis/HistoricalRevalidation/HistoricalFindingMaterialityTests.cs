using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

public sealed class HistoricalFindingMaterialityTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Theory]
    [InlineData("wording", nameof(HistoricalFindingChange.WordingOnly))]
    [InlineData("order", nameof(HistoricalFindingChange.Unchanged))]
    [InlineData("loss", nameof(HistoricalFindingChange.RecommendationEvidenceLost))]
    [InlineData("replacement", nameof(HistoricalFindingChange.RecommendationEvidenceLost))]
    [InlineData("action", nameof(HistoricalFindingChange.DecisionChanged))]
    [InlineData("basis", nameof(HistoricalFindingChange.DecisionChanged))]
    [InlineData("no-original-evidence", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("incomplete", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("missing-basis", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("other-scope", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("other-finding", nameof(HistoricalFindingChange.Inconclusive))]
    public void Compare_separates_wording_and_recommendation_evidence(string change, string expected)
    {
        Finding original = NewFinding(), corrected = NewFinding();
        if (change == "wording") corrected.Rationale = "The same scoped evidence supports this action.";
        if (change == "order") corrected.EvidenceRefs.Reverse();
        if (change is "loss" or "replacement") corrected.EvidenceRefs.Remove("inventory:acl");
        if (change == "replacement") corrected.EvidenceRefs.Add("inventory:unrelated");
        if (change == "action") corrected.RecommendedActions = ["Monitor without changing ingress"];
        if (change == "no-original-evidence") original.EvidenceRefs.Clear();
        if (change == "other-finding") corrected.FindingId = "different";
        var correctedScope = change == "other-scope"
            ? ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid())
            : Scope;
        string? key = change switch { "basis" => "decision-2", "missing-basis" => null, _ => "decision-1" };

        Assert.Equal(expected, HistoricalFindingMateriality.Compare(
            Scope, original, "decision-1", correctedScope, corrected, key, change != "incomplete").ToString());
    }

    private static Finding NewFinding() => new()
    {
        FindingId = "finding:test",
        FindingType = "access-boundary",
        Title = "Public ingress",
        Rationale = "Evidence supports changing the ingress setting.",
        EvidenceRefs = ["inventory:acl", "inventory:route"],
        RecommendedActions = ["Disable public ingress"],
    };
}
