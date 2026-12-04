using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class ProposedStateWhatIfPlannerTests
{
    [Fact]
    public void ComparePathCounts_includes_non_applied_disclaimer()
    {
        ProposedStateWhatIfResult result = ProposedStateWhatIfPlanner.ComparePathCounts(
            observedSecureNowPathCount: 5,
            proposedSecureNowPathCount: 3,
            changedPremise: "Remove shared NAT hop in proposal");

        result.NonAppliedDisclaimer.Should().Be(ProposedStateWhatIfResult.DefaultNonAppliedDisclaimer);
        result.Deltas.Should().ContainSingle();
        result.Deltas[0].ProposedPathCount.Should().Be(3);
    }
}