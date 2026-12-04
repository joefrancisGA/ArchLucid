using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InformationGainInvestigationOrderPlannerTests
{
    [Fact]
    public void Order_prefers_higher_marginal_high_severity_without_merging_scores()
    {
        IReadOnlyList<InformationGainInvestigationCandidate> ordered =
            InformationGainInvestigationOrderPlanner.Order(
            [
                new InformationGainInvestigationCandidate
                {
                    HypothesisKey = "low",
                    EvidenceQuestion = "q1",
                    OpenAssertionCount = 1,
                    MarginalUnresolvedHighSeverityCount = 0,
                },
                new InformationGainInvestigationCandidate
                {
                    HypothesisKey = "high",
                    EvidenceQuestion = "q2",
                    OpenAssertionCount = 1,
                    MarginalUnresolvedHighSeverityCount = 2,
                },
            ]);

        ordered[0].HypothesisKey.Should().Be("high");
    }
}