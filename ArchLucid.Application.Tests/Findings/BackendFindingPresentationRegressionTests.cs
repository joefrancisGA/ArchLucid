using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class BackendFindingPresentationRegressionTests
{
    private const string AddToGraph =
        "Update the architecture graph to include live inventory resources that are missing from the review.";

    [Theory]
    [InlineData("AWS", true)]
    [InlineData("AWS", false)]
    [InlineData("Azure", true)]
    [InlineData("Azure", false)]
    [InlineData("GCP", true)]
    [InlineData("GCP", false)]
    public void Resolve_RecommendsTheCorrectionForTheSideWithExtraResources(string inventoryName, bool graphOnly)
    {
        var presentation = InventoryReconciliationFindingPresentation.Resolve(
            inventoryName, inventorySnapshotAbsent: false,
            graphOnlyResourceCount: graphOnly ? 1 : 0,
            inventoryOnlyResourceCount: graphOnly ? 0 : 1);
        string correctGraph = CorrectGraphOnly(inventoryName);

        if (graphOnly)
        {
            Assert.Contains(correctGraph, presentation.RecommendedActions);
            Assert.DoesNotContain(AddToGraph, presentation.RecommendedActions);
            Assert.Contains("Inventory-only mismatches were not in this reconciliation result.", presentation.RecommendedActions);
        }
        else
        {
            Assert.Contains(AddToGraph, presentation.RecommendedActions);
            Assert.DoesNotContain(correctGraph, presentation.RecommendedActions);
            Assert.Contains("Graph-only mismatches were not in this reconciliation result.", presentation.RecommendedActions);
        }
    }

    [Fact]
    public void Resolve_RecommendsBothCorrectionsWhenBothSidesHaveExtraResources()
    {
        var presentation = InventoryReconciliationFindingPresentation.Resolve(
            "Azure", inventorySnapshotAbsent: false, graphOnlyResourceCount: 2, inventoryOnlyResourceCount: 4);

        Assert.Contains(CorrectGraphOnly("Azure"), presentation.RecommendedActions);
        Assert.Contains(AddToGraph, presentation.RecommendedActions);
        Assert.Equal(2, presentation.RecommendedActions.Count);
    }

    [Fact]
    public void Resolve_RecommendsCollectingInventoryRatherThanEditingGraphWhenInventoryWasNotStored()
    {
        var presentation = InventoryReconciliationFindingPresentation.Resolve(
            "GCP", inventorySnapshotAbsent: true, graphOnlyResourceCount: 2, inventoryOnlyResourceCount: 0);

        Assert.Contains("Collect or upload a scoped GCP inventory package and attach it to this review.", presentation.RecommendedActions);
        Assert.DoesNotContain(CorrectGraphOnly("GCP"), presentation.RecommendedActions);
        Assert.DoesNotContain(AddToGraph, presentation.RecommendedActions);
    }

    [Theory]
    [InlineData("\u00a0")]
    [InlineData("\u202f")]
    [InlineData("\u2028")]
    [InlineData(" ")]
    public void TryBuild_TreatsUnicodeWhitespaceAsASentenceSeparatorWithoutBreakingDecimals(string separator)
    {
        FindingInspectResponse inspect = new()
        {
            FindingId = "f1",
            Severity = FindingSeverity.Warning,
            DecisionRuleName = "Capacity rule",
            Evidence = [new FindingInspectEvidenceItem { Excerpt = "Capacity is below the minimum." }],
            RecommendedActions = [$"Raise capacity to 1.5 TB.{separator}Notify the operating team."],
            RunId = Guid.NewGuid(),
        };

        string? summary = new ReasoningSummaryBuilder().TryBuild(inspect);

        Assert.NotNull(summary);
        Assert.Contains("Raise capacity to 1.5 TB.", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Notify the operating team.", summary, StringComparison.Ordinal);
    }

    private static string CorrectGraphOnly(string inventoryName) =>
        $"Remove or re-label graph resources that are not present in the scoped {inventoryName} inventory.";
}
