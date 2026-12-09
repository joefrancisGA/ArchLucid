using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationAssuranceCheckpointBuilderTests
{
    [Fact]
    public void Build_adds_plan_approved_checkpoint_when_recommendation_is_confirmed()
    {
        Dictionary<string, string> attribution = new(StringComparer.Ordinal)
        {
            ["alpha"] = "module.shared",
            ["safe"] = "none",
        };

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:cand",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                InventorySnapshotId = Guid.NewGuid(),
            },
            LayerOptions =
            [
                new SystemicRootCauseRemediationLayerOption
                {
                    OptionId = "shared-module:cand",
                    RequiresHumanApproval = false,
                },
            ],
        };

        List<SystemicRemediationAssuranceCheckpointReceipt> checkpoints =
            SystemicRemediationAssuranceCheckpointBuilder.Build(attribution, advisory);

        checkpoints.Should().HaveCount(2);
        checkpoints[1].Instances["alpha"].Milestones.Should().Contain("plan-approved");
        checkpoints[1].Instances["safe"].State.Should().Be("unaffected");
    }
}