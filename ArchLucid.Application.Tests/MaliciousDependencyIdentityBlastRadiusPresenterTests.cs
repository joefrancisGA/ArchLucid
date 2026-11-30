using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MaliciousDependencyIdentityBlastRadiusPresenterTests
{
    [Fact]
    public void Fingerprints_without_leaking_raw_identity_values()
    {
        DependencyIdentityExposure exposure = new(
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "resource", "generation", "ci"),
            "secret-principal-id",
            "artifact-1",
            "binding-proof",
            ["GHSA-1"],
            ["Microsoft.Storage/storageAccounts/read"]);
        MaliciousDependencyIdentityExposureSummary summary =
            MaliciousDependencyIdentityBlastRadiusPresenter.ToSummary(exposure);
        Assert.Equal(16, summary.IdentityFingerprint.Length);
        Assert.DoesNotContain("secret", summary.IdentityFingerprint, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, summary.GrantedCapabilityCount);
    }
}
