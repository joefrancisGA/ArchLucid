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

    private Observation Sample() => new(_requirement, true, Guid.NewGuid(), At.AddMinutes(-1), At.AddMinutes(1));
}
