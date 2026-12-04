using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Acceptance")]
[Trait("Suite", "Core")]
public sealed class OperationalImpactFailoverAcceptanceTests
{
    private const string Service = "orders-service";
    private const string Primary = "primary-path";
    private const string Secondary = "secondary-path";

    [Fact]
    public void Equal_benefit_rollouts_prefer_independent_failover_but_do_not_clear_missing_topology()
    {
        var scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
        OperationalConcentrationReview Assess(bool shared, bool complete)
        {
            OperationalDependencyNode[] nodes =
            [
                new(Service, OperationalAvailability.Available, true, [[Primary, Secondary]]),
                new(Primary, OperationalAvailability.Available, false, [["identity"]]),
                new(Secondary, OperationalAvailability.Available, false, [[shared ? "identity" : "independent"]]),
                new("identity", OperationalAvailability.Available, false, []),
                new("independent", OperationalAvailability.Available, false, []),
            ];
            return OperationalDependencyConcentration.Assess(scope, scope, new(nodes, [], complete),
                [new(["identity"]), new(["identity", "independent"])])!;
        }

        var correlated = Assess(shared: true, complete: true);
        var independent = Assess(shared: false, complete: true);
        Assert.Equal(EqualBenefitRolloutComparison.Comparison.PreferRight,
            EqualBenefitRolloutComparison.Compare(scope, correlated, 12, independent, 12));
        Assert.Equal(EqualBenefitRolloutComparison.Comparison.Inconclusive,
            EqualBenefitRolloutComparison.Compare(scope, correlated, 12, Assess(false, false), 12));
        Assert.Equal(EqualBenefitRolloutComparison.Comparison.Inconclusive,
            EqualBenefitRolloutComparison.Compare(scope, correlated, 12, independent, 11));
    }

    [Fact]
    public void Losing_one_of_two_verified_paths_retains_the_service_in_the_complete_model()
    {
        OperationalImpactAssessment assessment = Assess([Primary], topologyComplete: true);

        Assert.Equal(OperationalAvailability.Unavailable, assessment.Services[Primary]);
        Assert.Equal(OperationalAvailability.Available, assessment.Services[Secondary]);
        Assert.Equal(OperationalAvailability.Available, assessment.Services[Service]);
        Assert.Equal(0, assessment.MinimumCriticalOutages);
        Assert.Equal(0, assessment.MaximumCriticalOutages);
        Assert.True(assessment.TopologyComplete);
        Assert.Equal(OperationalSafety.Safe, Review(assessment).Decision);
    }

    [Fact]
    public void A_surviving_known_path_does_not_certify_service_continuity_when_discovery_is_incomplete()
    {
        OperationalImpactAssessment assessment = Assess([Primary], topologyComplete: false);
        OperationalSafetyReview review = Review(assessment);

        Assert.Equal(OperationalAvailability.Unknown, assessment.Services[Service]);
        Assert.Equal(0, assessment.MinimumCriticalOutages);
        Assert.Equal(1, assessment.MaximumCriticalOutages);
        Assert.False(assessment.TopologyComplete);
        Assert.Equal(OperationalSafety.Unknown, review.Decision);
        Assert.Contains("topology-incomplete", review.Reasons);
        Assert.DoesNotContain("protected-service-unavailable", review.Reasons);
    }

    [Fact]
    public void Losing_both_paths_in_the_complete_model_is_an_outage_control()
    {
        OperationalImpactAssessment assessment = Assess([Primary, Secondary], topologyComplete: true);

        Assert.Equal(OperationalAvailability.Unavailable, assessment.Services[Service]);
        Assert.Equal(1, assessment.MinimumCriticalOutages);
        Assert.Equal(1, assessment.MaximumCriticalOutages);
        Assert.Equal(OperationalSafety.Unsafe, Review(assessment).Decision);
    }

    [Theory]
    [InlineData("shared-dns")]
    [InlineData("shared-identity")]
    public void Both_healthy_routes_fail_when_the_only_shared_required_dependency_is_removed(string shared)
    {
        OperationalDependencyNode[] nodes =
        [
            new(Service, OperationalAvailability.Available, Critical: true, Requires: [[Primary, Secondary]]),
            new(Primary, OperationalAvailability.Available, Critical: false, Requires: [[shared]]),
            new(Secondary, OperationalAvailability.Available, Critical: false, Requires: [[shared]]),
            new(shared, OperationalAvailability.Available, Critical: false, Requires: []),
        ];

        var singleRoute = OperationalImpactEvaluator.Assess(new(nodes, [Primary], TopologyComplete: true));
        Assert.Equal(OperationalAvailability.Available, singleRoute.Services[Service]);

        var commonMode = OperationalImpactEvaluator.Assess(new(nodes, [shared], TopologyComplete: true));
        Assert.Equal(OperationalAvailability.Unavailable, commonMode.Services[Primary]);
        Assert.Equal(OperationalAvailability.Unavailable, commonMode.Services[Secondary]);
        Assert.Equal(OperationalAvailability.Unavailable, commonMode.Services[Service]);
        Assert.Equal(1, commonMode.MinimumCriticalOutages);
        Assert.Equal(1, commonMode.MaximumCriticalOutages);
        Assert.Equal(OperationalSafety.Unsafe, Review(commonMode).Decision);

        var incomplete = OperationalImpactEvaluator.Assess(new(nodes, [Primary], TopologyComplete: false));
        Assert.Equal(OperationalAvailability.Unknown, incomplete.Services[Service]);
        Assert.Equal(OperationalSafety.Unknown, Review(incomplete).Decision);
    }

    [Fact]
    public void One_common_mode_loss_counts_each_affected_service_but_spares_independent_failover()
    {
        OperationalDependencyNode[] nodes =
        [
            new("orders", OperationalAvailability.Available, Critical: true, Requires: [[Primary, Secondary]]),
            new("billing", OperationalAvailability.Available, Critical: true, Requires: [[Secondary, Primary]]),
            new("support", OperationalAvailability.Available, Critical: true, Requires: [[Primary, "independent-route"]]),
            new(Primary, OperationalAvailability.Available, Critical: false, Requires: [["shared"]]),
            new(Secondary, OperationalAvailability.Available, Critical: false, Requires: [["shared"]]),
            new("shared", OperationalAvailability.Available, Critical: false, Requires: []),
            new("independent-route", OperationalAvailability.Available, Critical: false, Requires: []),
        ];
        var routeLoss = OperationalImpactEvaluator.Assess(new(nodes, [Primary], TopologyComplete: true));
        Assert.Equal(OperationalAvailability.Available, routeLoss.Services["orders"]);
        Assert.Equal(OperationalAvailability.Available, routeLoss.Services["billing"]);
        Assert.Equal(OperationalAvailability.Available, routeLoss.Services["support"]);
        Assert.Equal(0, routeLoss.MaximumCriticalOutages);

        var commonLoss = OperationalImpactEvaluator.Assess(new(nodes, ["shared"], TopologyComplete: true));
        Assert.Equal(OperationalAvailability.Unavailable, commonLoss.Services["orders"]);
        Assert.Equal(OperationalAvailability.Unavailable, commonLoss.Services["billing"]);
        Assert.Equal(OperationalAvailability.Available, commonLoss.Services["support"]);
        Assert.Equal(2, commonLoss.MinimumCriticalOutages);
        Assert.Equal(2, commonLoss.MaximumCriticalOutages);
        Assert.Equal(OperationalSafety.Unsafe, OperationalImpactEvaluator.Review(commonLoss,
            new(["orders"], MaxCriticalOutages: 1, Preflight: true, Rollback: true, Approval: true)).Decision);
    }

    private static OperationalImpactAssessment Assess(IReadOnlyList<string> removed, bool topologyComplete) =>
        OperationalImpactEvaluator.Assess(new OperationalScenario(
            [
                new(Service, OperationalAvailability.Available, Critical: true, Requires: [[Primary, Secondary]]),
                new(Primary, OperationalAvailability.Available, Critical: false, Requires: []),
                new(Secondary, OperationalAvailability.Available, Critical: false, Requires: []),
            ],
            removed,
            topologyComplete));

    private static OperationalSafetyReview Review(OperationalImpactAssessment result) =>
        OperationalImpactEvaluator.Review(result, new OperationalSafetyPolicy(
            [Service], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true));
}
