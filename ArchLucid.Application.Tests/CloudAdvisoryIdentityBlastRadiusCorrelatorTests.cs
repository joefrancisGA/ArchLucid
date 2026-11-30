using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Scoping;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class CloudAdvisoryIdentityBlastRadiusCorrelatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);
    private static readonly RuntimeObservationRequest Request = new(Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), "resource", "generation", "python");
    private static readonly ScopeContext Scope = new()
        { TenantId = Request.TenantId, WorkspaceId = Request.WorkspaceId, ProjectId = Request.ProjectId };

  [Fact]
    public void Correlates_advisory_to_identity_binding()
    {
        VerifiedRuntimeAdvisory advisory = new("ADV-1", "python", "pypi", "pip", "1.0.0", "2.0.0",
            "advisory-evidence", Now.AddHours(-1), Now.AddHours(1), []);
        VerifiedDependencyIdentityBinding binding = new(Request, "advisory-evidence:ADV-1", "identity", true,
            ["graph.read"], "bind-evidence", Now.AddMinutes(-1), Now.AddHours(1));
        IReadOnlyList<DependencyIdentityExposure> exposures = CloudAdvisoryIdentityBlastRadiusCorrelator.Correlate(
            Scope, Request, advisory, [binding], Now, TimeSpan.FromHours(1));
        Assert.Single(exposures);
    }

    [Fact]
    public void Cross_tenant_scope_rejected()
    {
        VerifiedRuntimeAdvisory advisory = new("ADV-1", "python", "pypi", "pip", "1.0.0", "2.0.0",
            "advisory-evidence", Now.AddHours(-1), Now.AddHours(1), []);
        ScopeContext otherTenant = new() { TenantId = Guid.NewGuid(), WorkspaceId = Request.WorkspaceId, ProjectId = Request.ProjectId };
        Assert.Empty(CloudAdvisoryIdentityBlastRadiusCorrelator.Correlate(
            otherTenant, Request, advisory, [], Now, TimeSpan.FromHours(1)));
    }
}
