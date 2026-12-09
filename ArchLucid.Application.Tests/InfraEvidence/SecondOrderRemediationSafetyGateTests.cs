using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecondOrderRemediationSafetyGateTests
{
    [Fact]
    public void Correlated_contingency_blocks_when_shared_dependency_fails_both_services()
    {
        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());

        OperationalDependencyNode[] nodes =
        [
            new("shared-power", OperationalAvailability.Available, false, []),
            new("replica-a", OperationalAvailability.Available, false, [["shared-power"]]),
            new("replica-b", OperationalAvailability.Available, false, [["shared-power"]]),
            new("checkout", OperationalAvailability.Available, true, [["replica-a", "replica-b"]]),
            new("shipping", OperationalAvailability.Available, true, [["replica-b", "replica-a"]]),
        ];

        OperationalScenario baseline = new(nodes, [], TopologyComplete: true);
        OperationalScenario proposed = new(nodes, [], TopologyComplete: true);
        OperationalSafetyPolicy policy = new(["checkout", "shipping"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true);
        IReadOnlyList<OperationalDependencyContingency> contingencies = [new(["shared-power"])];

        SecondOrderRemediationSafetyGate.Review review = SecondOrderRemediationSafetyGate.Evaluate(
            scope,
            baseline,
            proposed,
            policy,
            contingencies);

        Assert.Equal(SecondOrderRemediationSafetyGate.Verdict.Blocked, review.Decision);
        Assert.NotNull(review.Concentration);
    }

    [Fact]
    public void Replica_loss_contingency_remains_eligible_on_independent_topology()
    {
        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());

        OperationalDependencyNode[] nodes =
        [
            new("shared-power", OperationalAvailability.Available, false, []),
            new("replica-a", OperationalAvailability.Available, false, [["shared-power"]]),
            new("replica-b", OperationalAvailability.Available, false, [["shared-power"]]),
            new("checkout", OperationalAvailability.Available, true, [["replica-a", "replica-b"]]),
            new("shipping", OperationalAvailability.Available, true, [["replica-b", "replica-a"]]),
        ];

        OperationalScenario baseline = new(nodes, [], TopologyComplete: true);
        OperationalScenario proposed = new(nodes, [], TopologyComplete: true);
        OperationalSafetyPolicy policy = new(["checkout", "shipping"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true);
        IReadOnlyList<OperationalDependencyContingency> contingencies = [new(["replica-a"])];

        SecondOrderRemediationSafetyGate.Review review = SecondOrderRemediationSafetyGate.Evaluate(
            scope,
            baseline,
            proposed,
            policy,
            contingencies);

        Assert.Equal(SecondOrderRemediationSafetyGate.Verdict.Eligible, review.Decision);
        Assert.False(review.Counterfactual!.IntroducedUnsafeDecision);
    }
}