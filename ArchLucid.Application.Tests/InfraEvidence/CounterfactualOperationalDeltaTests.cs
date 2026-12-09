using ArchLucid.Application.InfraEvidence.OperationalImpact;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class CounterfactualOperationalDeltaTests
{
    [Fact]
    public void Resilience_harmful_consolidation_introduces_unsafe_operational_decision()
    {
        OperationalDependencyNode[] baselineNodes =
        [
            new("checkout", OperationalAvailability.Available, true, [["path-a", "path-b"]]),
            new("path-a", OperationalAvailability.Available, false, []),
            new("path-b", OperationalAvailability.Available, false, []),
        ];
        OperationalDependencyNode[] proposedNodes =
        [
            new("checkout", OperationalAvailability.Available, true, [["only-path"]]),
            new("only-path", OperationalAvailability.Unavailable, false, []),
        ];

        OperationalScenario baseline = new(baselineNodes, [], TopologyComplete: true);
        OperationalScenario proposed = new(proposedNodes, [], TopologyComplete: true);
        OperationalSafetyPolicy policy = new(["checkout"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true);

        CounterfactualOperationalDelta.Review review =
            CounterfactualOperationalDelta.Compare(baseline, proposed, policy);

        Assert.True(review.IntroducedUnsafeDecision);
        Assert.Equal(OperationalSafety.Safe, review.BaselineSafety.Decision);
        Assert.Equal(OperationalSafety.Unsafe, review.ProposedSafety.Decision);
        Assert.Contains("checkout", review.ServicesWithChangedAvailability);
    }

    [Fact]
    public void Independent_failover_preserves_safety_without_positive_delta()
    {
        OperationalDependencyNode[] nodes =
        [
            new("service", OperationalAvailability.Available, true, [["primary", "secondary"]]),
            new("primary", OperationalAvailability.Available, false, [["domain-a"]]),
            new("secondary", OperationalAvailability.Available, false, [["domain-b"]]),
            new("domain-a", OperationalAvailability.Available, false, []),
            new("domain-b", OperationalAvailability.Available, false, []),
        ];

        OperationalScenario baseline = new(nodes, [], TopologyComplete: true);
        OperationalScenario proposed = new(nodes, ["domain-a"], TopologyComplete: true);
        OperationalSafetyPolicy policy = new(["service"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true);

        CounterfactualOperationalDelta.Review review =
            CounterfactualOperationalDelta.Compare(baseline, proposed, policy);

        Assert.False(review.IntroducedUnsafeDecision);
        Assert.Equal(0, review.CriticalOutageDeltaMin);
        Assert.Equal(0, review.CriticalOutageDeltaMax);
        Assert.Equal(OperationalSafety.Safe, review.ProposedSafety.Decision);
    }
}