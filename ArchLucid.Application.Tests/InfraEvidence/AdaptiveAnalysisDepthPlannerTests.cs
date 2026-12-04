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
}