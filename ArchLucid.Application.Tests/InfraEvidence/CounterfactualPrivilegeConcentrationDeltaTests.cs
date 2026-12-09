using ArchLucid.Application.InfraEvidence.OperationalImpact;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class CounterfactualPrivilegeConcentrationDeltaTests
{
    [Fact]
    public void Equal_grant_count_can_still_introduce_concentration()
    {
        CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant[] baseline =
        [
            new("principal-a", "checkout"),
            new("principal-b", "shipping"),
        ];
        CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant[] proposed =
        [
            new("principal-a", "checkout"),
            new("principal-a", "shipping"),
        ];

        CounterfactualPrivilegeConcentrationDelta.Review review =
            CounterfactualPrivilegeConcentrationDelta.Compare(baseline, proposed);

        Assert.Equal(0, review.BaselineConcentratedPrincipalCount);
        Assert.Equal(1, review.ProposedConcentratedPrincipalCount);
        Assert.Equal(["principal-a"], review.IntroducedConcentratedPrincipals);
        Assert.Empty(review.RemovedConcentratedPrincipals);
    }
}