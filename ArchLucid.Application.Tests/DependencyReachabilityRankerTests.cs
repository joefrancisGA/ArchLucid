using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Scoping;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DependencyReachabilityRankerTests
{
    private static readonly RuntimeObservationRequest Request = new(Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), "resource", "generation", "dotnet");

    [Fact]
    public void Ranks_potential_reachability_from_granted_capabilities()
    {
        DependencyIdentityExposure exposure = new(Request, "identity", "artifact", "bind",
            ["GHSA-1"], ["storage.read", "site-recovery.replicate"]);
        (string evidenceClass, IReadOnlyList<string> resources, IReadOnlyList<string> containment) =
            DependencyReachabilityRanker.Rank(exposure);
        Assert.Equal(DependencyReachabilityEvidenceClass.PotentialReachability, evidenceClass);
        Assert.Contains("azure:storage:blob", resources);
        Assert.Contains("azure:site-recovery:protected-item", resources);
        Assert.NotEmpty(containment);
    }

    [Fact]
    public void Unknown_when_no_capabilities()
    {
        DependencyIdentityExposure exposure = new(Request, "identity", "artifact", "bind", [], []);
        (string evidenceClass, IReadOnlyList<string> resources, IReadOnlyList<string> containment) =
            DependencyReachabilityRanker.Rank(exposure);
        Assert.Equal(DependencyReachabilityEvidenceClass.UnknownEvidence, evidenceClass);
        Assert.Empty(resources);
        Assert.Contains(containment, hint => hint.Contains("identity", StringComparison.OrdinalIgnoreCase));
    }
}
