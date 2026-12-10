using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationPortfolioSecondOrderSafetyTests
{
    [Fact]
    public void Shared_power_contingency_maps_to_blocked_portfolio_issue()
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

        RemediationPortfolioSecondOrderReview review = new(
            scope,
            new OperationalScenario(nodes, [], TopologyComplete: true),
            new OperationalScenario(nodes, [], TopologyComplete: true),
            new OperationalSafetyPolicy(["checkout", "shipping"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true),
            [new OperationalDependencyContingency(["shared-power"])]);

        IReadOnlyList<PortfolioIssue> issues = RemediationPortfolioSecondOrderSafety.Evaluate(review);

        Assert.Contains(issues, issue => issue.Reason == "second_order_operational_blocked");
        Assert.True(RemediationPortfolioSecondOrderSafety.BlocksModeledPortfolio(review));
    }
}