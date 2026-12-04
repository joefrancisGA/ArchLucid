using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Scoping;

using static ArchLucid.Decisioning.Feasibility.AzureRemediationPrerequisite;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureRemediationAdvisoryReaderTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Equal_regional_capability_does_not_turn_a_denial_or_borrowed_entitlement_into_advice_to_proceed()
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var project = scope.ToProjectScopeKey();
        var capability = new Observation(new(project, "eastus", "fixture-feature"), true, Guid.NewGuid(),
            At.AddMinutes(-1), At.AddMinutes(1));
        var granted = new EntitlementObservation(new(project, a, "eastus", "fixture-feature"), true, Guid.NewGuid(),
            At.AddMinutes(-1), At.AddMinutes(1));
        var denied = granted with { Requirement = granted.Requirement with { SubscriptionId = b }, Granted = false, EvidenceId = Guid.NewGuid() };
        using CancellationTokenSource cancellation = new();

        var reader = new AzureRemediationAdvisoryReader(new EvidenceSource((target, token) =>
        {
            Assert.Equal(project, target.Scope);
            Assert.Equal("eastus", target.Region);
            Assert.Equal("fixture-feature", target.Capability);
            Assert.Equal(cancellation.Token, token);
            return new(capability, target.SubscriptionId == a ? granted : denied);
        }), new FixedClock());

        var allowed = await reader.ReadAsync(scope, a, "eastus", "fixture-feature", cancellation.Token);
        var rejected = await reader.ReadAsync(scope, b, "eastus", "fixture-feature", cancellation.Token);
        Assert.Equal(allowed.RegionalCapability, rejected.RegionalCapability);
        Assert.Equal(Status.Satisfied, rejected.RegionalCapability.Verdict);
        Assert.Equal(Status.Satisfied, allowed.SubscriptionEntitlement.Verdict);
        Assert.Equal(Status.Unavailable, rejected.SubscriptionEntitlement.Verdict);
        Assert.Equal(denied.EvidenceId, rejected.SubscriptionEntitlement.EvidenceId);
        Assert.Contains("blocked by subscription entitlement", rejected.SubscriptionEntitlement.NextStep, StringComparison.Ordinal);

        var staleSource = new AzureRemediationAdvisoryReader(new EvidenceSource((_, _) => new(capability, granted)), new FixedClock());
        var borrowed = await staleSource.ReadAsync(scope, b, "eastus", "fixture-feature", cancellation.Token);
        Assert.Equal(Status.Satisfied, borrowed.RegionalCapability.Verdict);
        Assert.Equal(Status.Unverified, borrowed.SubscriptionEntitlement.Verdict);
        Assert.Null(borrowed.SubscriptionEntitlement.EvidenceId);
        Assert.Contains("Collect current entitlement evidence", borrowed.SubscriptionEntitlement.NextStep, StringComparison.Ordinal);
    }

    private sealed class EvidenceSource(Func<EntitlementRequirement, CancellationToken, AzureRemediationAdvisoryEvidence?> read)
        : IAzureRemediationAdvisoryEvidenceSource
    {
        public Task<AzureRemediationAdvisoryEvidence?> ReadAsync(EntitlementRequirement target, CancellationToken cancellationToken) =>
            Task.FromResult(read(target, cancellationToken));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => At;
    }
}
