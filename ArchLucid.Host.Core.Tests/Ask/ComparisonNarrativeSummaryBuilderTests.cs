using System.Text.Json;

using ArchLucid.Core.Comparison;
using ArchLucid.Host.Core.Ask;

using FluentAssertions;

namespace ArchLucid.Host.Core.Tests.Ask;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ComparisonNarrativeSummaryBuilderTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Serializes_excluded_duplicate_key_count_separately_from_the_highlight_budget(int conflictCount)
    {
        ComparisonResult comparison = new()
        {
            DecisionChanges = [new DecisionDelta { DecisionKey = "decision", ChangeType = "Modified" }],
            RequirementChanges = [new RequirementDelta { RequirementName = "requirement", ChangeType = "Changed" }],
            SecurityChanges = [new SecurityDelta { ControlName = "control", BaseStatus = "Old", TargetStatus = "New" }],
            TopologyChanges = [new TopologyDelta { Resource = "resource", ChangeType = "Added" }],
            CostChanges = [new CostDelta { BaseCost = 100, TargetCost = 120 }],
            DuplicateKeyConflicts = Enumerable.Range(0, conflictCount)
                .Select(index => new ComparisonDuplicateKeyConflict
                {
                    Section = "decisions",
                    Key = $"ambiguous-key-{index}",
                    Count = 2,
                })
                .ToList(),
            TotalDeltaCount = 5 + conflictCount,
            SummaryHighlights =
            [
                "1 decision change(s).",
                "1 requirement change(s).",
                "1 security posture delta(s).",
                "1 topology resource change(s).",
                "Maximum monthly cost changed.",
            ],
        };
        if (conflictCount > 0)
            comparison.SummaryHighlights.Add($"{conflictCount} duplicate comparison key conflict(s).");

        var summary = ComparisonNarrativeSummaryBuilder.Build(comparison);
        JsonSerializerOptions options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        JsonElement payload = JsonSerializer.SerializeToElement(summary, options);

        payload.TryGetProperty("excludedDuplicateKeyConflictCount", out JsonElement excludedCount).Should().BeTrue();
        excludedCount.GetInt32().Should().Be(conflictCount);
        payload.GetProperty("totalDeltaCount").GetInt32().Should().Be(5 + conflictCount);
        payload.GetProperty("summaryHighlights").GetArrayLength().Should().Be(5);
        payload.GetRawText().Should().NotContain("ambiguous-key-");
    }
}
