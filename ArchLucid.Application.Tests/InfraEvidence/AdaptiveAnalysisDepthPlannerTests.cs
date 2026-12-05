using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class AdaptiveAnalysisDepthPlannerTests
{
    [Fact]
    public void Plan_exhausts_budget_with_explicit_stop()
    {
        IReadOnlyList<AdaptiveAnalysisBudgetTraceEntry> trace = AdaptiveAnalysisDepthPlanner.Plan(
            [
                new AdaptiveAnalysisBranchSignal { BranchKey = "a", InternetExposed = true },
                new AdaptiveAnalysisBranchSignal { BranchKey = "b", HasContradiction = true },
            ],
            maxBudgetUnits: 3);

        trace.Should().HaveCount(2);
        trace[1].Reason.Should().Be(AdaptiveAnalysisExtensionReason.BudgetExhausted);
        trace[1].Extended.Should().BeFalse();
    }

    [Fact]
    public void Plan_skips_missing_rows_before_sorting_without_changing_budget()
    {
        IReadOnlyList<AdaptiveAnalysisBudgetTraceEntry> trace = AdaptiveAnalysisDepthPlanner.Plan(
            [
                new AdaptiveAnalysisBranchSignal { BranchKey = "b", HasContradiction = true },
                null!,
                new AdaptiveAnalysisBranchSignal { BranchKey = "a", HasContradiction = true },
            ],
            maxBudgetUnits: 3);

        trace.Select(static entry => entry.BranchKey).Should().Equal("a", "b");
        trace[0].BudgetConsumedUnits.Should().Be(3);
        trace[1].Reason.Should().Be(AdaptiveAnalysisExtensionReason.BudgetExhausted);
    }

    [Fact]
    public void Plan_applies_an_extension_that_exactly_spends_the_remaining_budget()
    {
        IReadOnlyList<AdaptiveAnalysisBudgetTraceEntry> trace = AdaptiveAnalysisDepthPlanner.Plan(
            [
                new AdaptiveAnalysisBranchSignal { BranchKey = "a", HasContradiction = true },
                new AdaptiveAnalysisBranchSignal { BranchKey = "b", HasContradiction = true },
            ],
            maxBudgetUnits: 3);

        trace.Should().HaveCount(2);
        trace[0].BranchKey.Should().Be("a");
        trace[0].Reason.Should().Be(AdaptiveAnalysisExtensionReason.Contradiction);
        trace[0].BudgetConsumedUnits.Should().Be(3);
        trace[0].Extended.Should().BeTrue();
        trace[1].Reason.Should().Be(AdaptiveAnalysisExtensionReason.BudgetExhausted);
        trace[1].BudgetConsumedUnits.Should().Be(0);
        trace[1].Extended.Should().BeFalse();
    }
}