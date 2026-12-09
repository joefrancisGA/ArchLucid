using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioCompareMappingTests
{
    [Fact]
    public void Map_sets_second_order_human_approval_on_ready_options_only()
    {
        PortfolioAdvisoryPlan plan = new([], [], [], 12, new PortfolioResourceUsage(0, [], 0));
        PortfolioOptionAssessment ready = new(
            "shared-module:fix",
            RemediationCausalLayer.SharedModule,
            PortfolioOptionStatus.ReadyWithinModeledBounds,
            plan,
            []);

        PortfolioOptionAssessment blocked = new(
            "resource:patch",
            RemediationCausalLayer.Resource,
            PortfolioOptionStatus.PrerequisiteFailed,
            null,
            [])
        {
            Prerequisites = [],
        };

        Dictionary<string, SystemicRootCauseRemediationLayerOption> layers = new(StringComparer.Ordinal)
        {
            ["shared-module:fix"] = new() { OptionId = "shared-module:fix", Layer = RemediationCausalLayerKind.SharedModule },
            ["resource:patch"] = new()
            {
                OptionId = "resource:patch",
                Layer = RemediationCausalLayerKind.Resource,
                RequiresHumanApproval = true,
            },
        };

        IReadOnlyList<string> secondOrderGaps = ["shared_failure_domain_hypothesis:primary+standby"];

        SystemicRootCausePortfolioOptionAssessment readyRow =
            SystemicRootCausePortfolioCompareOptionMapper.Map(ready, layers, secondOrderGaps);

        readyRow.RequiresHumanApprovalForSecondOrderRisk.Should().BeTrue();
        readyRow.RequiresHumanApproval.Should().BeTrue();

        SystemicRootCausePortfolioOptionAssessment blockedRow =
            SystemicRootCausePortfolioCompareOptionMapper.Map(blocked, layers, secondOrderGaps);

        blockedRow.RequiresHumanApprovalForSecondOrderRisk.Should().BeFalse();
        blockedRow.RequiresHumanApproval.Should().BeTrue();
    }
}