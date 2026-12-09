using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Time.Testing;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationSecondOrderWorkbenchAdvisoryTests
{
    [Fact]
    public async Task Shared_power_review_blocks_approval_in_advisory()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ProjectSnapshotScopeKey snapshot = ProjectSnapshotScopeKey.Create(scope, Guid.NewGuid());
        OperationalDependencyNode[] nodes =
        [
            new("shared-power", OperationalAvailability.Available, false, []),
            new("replica-a", OperationalAvailability.Available, false, [["shared-power"]]),
            new("replica-b", OperationalAvailability.Available, false, [["shared-power"]]),
            new("checkout", OperationalAvailability.Available, true, [["replica-a", "replica-b"]]),
            new("shipping", OperationalAvailability.Available, true, [["replica-b", "replica-a"]]),
        ];

        ReviewedSecondOrderPlanningInput input = new(
            DateTimeOffset.UtcNow.AddMinutes(10),
            new RemediationPortfolioSecondOrderReview(
                snapshot,
                new OperationalScenario(nodes, [], TopologyComplete: true),
                new OperationalScenario(nodes, [], TopologyComplete: true),
                new OperationalSafetyPolicy(["checkout", "shipping"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true),
                [new OperationalDependencyContingency(["shared-power"])]));

        FakeSource source = new(scope, input);
        RemediationSecondOrderWorkbenchAdvisory advisory = new(source, new FakeTimeProvider(DateTimeOffset.UtcNow));

        RemediationSecondOrderPlanningAdvisory? result = await advisory.ReadAsync(scope, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("blocked", result!.Verdict);
        Assert.True(result.BlocksApproval);
    }

    private sealed class FakeSource(ProjectScopeKey scope, ReviewedSecondOrderPlanningInput input) : IReviewedSecondOrderPlanningSource
    {
        public Task<ReviewedSecondOrderPlanningInput?> ReadAsync(ProjectScopeKey requested, CancellationToken cancellationToken) =>
            Task.FromResult<ReviewedSecondOrderPlanningInput?>(requested == scope ? input : null);
    }
}