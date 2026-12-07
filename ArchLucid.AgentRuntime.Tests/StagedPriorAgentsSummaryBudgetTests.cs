using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StagedPriorAgentsSummaryBudgetTests
{
    [Fact]
    public void Truncation_marker_fits_inside_total_summary_budget()
    {
        StagedCriticAgentOptions options = new()
        {
            SummaryMaxTotalChars = 2_000,
            SummaryPerAgentMaxChars = 4_000,
            MaxClaimsPerAgentIncluded = 20,
            MaxClaimLineChars = 500,
        };
        string text = string.Concat(Enumerable.Repeat("service inventory confirmed ", 15));
        AgentResult result = MakeResult(Enumerable.Repeat(text, 20).ToList());

        string message = StagedPriorAgentsSummaryBuilder.CreateNote([result], options).Message;

        Assert.StartsWith("## Topology", message);
        Assert.EndsWith("…", message);
        Assert.Equal(2_000, message.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Claim_excerpt_reserves_marker_without_splitting_a_scalar(bool supplementaryBoundary)
    {
        const string prefix = "  - ";
        const int budget = 40;
        string payload = new string('x', supplementaryBoundary ? 38 : 40)
            + (supplementaryBoundary ? "🚀" : "y") + " tail";
        StagedCriticAgentOptions options = new() { MaxClaimLineChars = budget };

        string message = StagedPriorAgentsSummaryBuilder.CreateNote([MakeResult([payload])], options).Message;
        int excerptStart = message.IndexOf(prefix, StringComparison.Ordinal);
        Assert.True(excerptStart >= 0);
        // Whole-section prompt redaction sanitizes trailing line endings to underscores.
        string excerpt = message[(excerptStart + prefix.Length)..].TrimEnd('_');
        string expected = new string('x', supplementaryBoundary ? 38 : 39) + "…";

        Assert.Equal(expected, excerpt);
    }

    private static AgentResult MakeResult(List<string> claims) => new()
    {
        AgentType = AgentType.Topology,
        ResultId = "r1",
        TaskId = "t1",
        Confidence = 0.5,
        Claims = claims,
        EvidenceRefs = [],
    };
}
