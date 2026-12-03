using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Feasibility;

using static ArchLucid.Decisioning.Feasibility.AzureRemediationPrerequisite;

namespace ArchLucid.Decisioning.Tests.Feasibility;

[Trait("Category", "Unit")]
public sealed class AzureRemediationPrerequisiteTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 17, 0, 0, TimeSpan.Zero);
    private readonly Requirement _requirement =
        new(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), "eastus2", "synthetic-private-endpoint");

    [Theory]
    [InlineData(true, "Continue")]
    [InlineData(false, "Check an allowed")]
    [InlineData(null, "Collect current")]
    public void Same_recommendation_distinguishes_available_unavailable_and_missing_evidence(bool? available, string nextStep)
    {
        Observation? evidence = available.HasValue ? Sample() with { Available = available.Value } : null;
        var result = Evaluate(_requirement, evidence, At);
        Assert.Equal(evidence?.EvidenceId, result.EvidenceId);
        Assert.Equal(available switch { true => Status.Satisfied, false => Status.Unavailable, _ => Status.Unverified },
            result.Verdict);
        Assert.StartsWith(nextStep, result.NextStep);
    }

    [Theory]
    [InlineData("project")]
    [InlineData("region")]
    [InlineData("capability")]
    [InlineData("future")]
    [InlineData("expired")]
    [InlineData("missing-id")]
    public void Unusable_evidence_does_not_support_a_verdict_or_disclose_its_identifier(string mismatch)
    {
        var sample = Sample();
        sample = mismatch switch
        {
            "project" => sample with { Requirement = _requirement with {
                Scope = ProjectScopeKey.Create(_requirement.Scope.TenantId, _requirement.Scope.WorkspaceId, Guid.NewGuid()) } },
            "region" => sample with { Requirement = _requirement with { Region = "westus2" } },
            "capability" => sample with { Requirement = _requirement with { Capability = "other-capability" } },
            "future" => sample with { ObservedAt = At.AddSeconds(1) },
            "expired" => sample with { ExpiresAt = At },
            _ => sample with { EvidenceId = Guid.Empty },
        };

        var result = Evaluate(_requirement, sample, At);
        Assert.Equal(Status.Unverified, result.Verdict);
        Assert.Null(result.EvidenceId);
    }

    [Theory]
    [InlineData("unsupplied", "Unverified", "Collect current")]
    [InlineData("denied", "Unavailable", "This option is blocked")]
    [InlineData("granted", "Satisfied", "Continue")]
    [InlineData("different-subscription", "Unverified", "Collect current")]
    [InlineData("different-tenant", "Unverified", "Collect current")]
    [InlineData("different-region", "Unverified", "Collect current")]
    [InlineData("expired", "Unverified", "Collect current")]
    public void Subscription_entitlement_is_not_inferred_from_regional_capability(
        string variant, string expected, string next)
    {
        var required = new EntitlementRequirement(_requirement.Scope, Guid.NewGuid(),
            _requirement.Region, _requirement.Capability);
        var denied = new EntitlementObservation(required, false, Guid.NewGuid(), At.AddMinutes(-1), At.AddMinutes(1));
        var observed = variant switch
        {
            "unsupplied" => null,
            "granted" => denied with { Granted = true },
            "different-subscription" => denied with { Requirement = required with { SubscriptionId = Guid.NewGuid() } },
            "different-tenant" => denied with { Requirement = required with
            {
                Scope = ProjectScopeKey.Create(Guid.NewGuid(), required.Scope.WorkspaceId, required.Scope.ProjectId),
            } },
            "different-region" => denied with { Requirement = required with { Region = "westus2" } },
            "expired" => denied with { ExpiresAt = At },
            _ => denied,
        };

        Assert.Equal(Status.Satisfied, Evaluate(_requirement, Sample(), At).Verdict);
        var assessment = EvaluateEntitlement(required, observed, At);
        Assert.Equal(expected, assessment.Verdict.ToString());
        Assert.StartsWith(next, assessment.NextStep);
        Assert.Equal(expected == "Unverified" ? (Guid?)null : denied.EvidenceId, assessment.EvidenceId);
    }

    [Fact]
    public void Equal_provider_capability_yields_two_different_subscription_recommendations()
    {
        var archLucidProject = _requirement.Scope;
        var secureNowProject = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var secureNowRequirement = _requirement with { Scope = secureNowProject };
        var archLucid = new EntitlementRequirement(archLucidProject, Guid.NewGuid(), _requirement.Region, _requirement.Capability);
        var secureNow = new EntitlementRequirement(secureNowProject, Guid.NewGuid(), _requirement.Region, _requirement.Capability);
        var granted = new EntitlementObservation(archLucid, true, Guid.NewGuid(), At.AddMinutes(-1), At.AddMinutes(1));
        var denied = granted with { Requirement = secureNow, Granted = false, EvidenceId = Guid.NewGuid() };
        Assert.Equal(Status.Satisfied, Evaluate(_requirement, Sample(), At).Verdict);
        Assert.Equal(Status.Satisfied, Evaluate(secureNowRequirement, Sample() with { Requirement = secureNowRequirement }, At).Verdict);

        var eligible = EvaluateEntitlement(archLucid, granted, At);
        var ineligible = EvaluateEntitlement(secureNow, denied, At);
        Assert.Equal(Status.Satisfied, eligible.Verdict);
        Assert.StartsWith("Continue", eligible.NextStep);
        Assert.Equal(Status.Unavailable, ineligible.Verdict);
        Assert.False(string.IsNullOrWhiteSpace(ineligible.NextStep));

        var borrowed = EvaluateEntitlement(secureNow, granted, At);
        Assert.Equal(Status.Unverified, borrowed.Verdict);
        Assert.Null(borrowed.EvidenceId);
        Assert.False(string.IsNullOrWhiteSpace(borrowed.NextStep));
    }

    private Observation Sample() => new(_requirement, true, Guid.NewGuid(), At.AddMinutes(-1), At.AddMinutes(1));
}
