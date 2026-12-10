using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskPortfolioActionHopInvalidationEvaluatorTests
{
    private static readonly Guid PathB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ResourceDropped = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public void Evaluate_emits_hop_invalidation_when_dropped_resource_on_invalidated_path()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:module-a",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                Actions =
                [
                    new()
                    {
                        LinkedLayerOptionId = "shared-module:module-a",
                        TargetCloudResourceId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc").ToString("D"),
                    },
                    new()
                    {
                        LinkedLayerOptionId = "resource:module-b:finding-1",
                        TargetCloudResourceId = ResourceDropped.ToString("D"),
                    },
                ],
            },
        };

        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CandidateId = "module-a", CorrelatedAttackPathIds = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa").ToString("D")] },
            new() { CandidateId = "module-b", CorrelatedAttackPathIds = [PathB.ToString("D")] },
        ];

        List<SecurityEvidencePathWithHops> paths =
        [
            new(
                new SecurityEvidencePathRecord { PathId = PathB },
                [new SecurityEvidencePathHopRecord { CloudResourceId = ResourceDropped }]),
        ];

        SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Result result =
            SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Evaluate(advisory, candidates, paths);

        result.AdvisoryGaps.Should()
            .Contain($"attack_path_hop_invalidation:{ResourceDropped:D}:{PathB:D}".ToLowerInvariant());
        result.EvidenceGaps.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_evidence_gap_when_recommended_actions_lack_resource_targets()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:module-a",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                Actions =
                [
                    new() { LinkedLayerOptionId = "shared-module:module-a" },
                ],
            },
        };

        SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Result result =
            SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Evaluate(
                advisory,
                [new() { CandidateId = "module-a" }],
                []);

        result.EvidenceGaps.Should().Contain("portfolio_recommended_action_resources_unmapped");
    }
}