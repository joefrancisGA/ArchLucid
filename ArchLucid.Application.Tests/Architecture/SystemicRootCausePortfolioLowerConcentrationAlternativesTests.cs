using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioLowerConcentrationAlternativesTests
{
    [Fact]
    public void SelectReadyOptionIds_returns_resource_layers_when_blocked()
    {
        PortfolioAdvisoryPlan resourcePlan = new([], [], [], 20, new PortfolioResourceUsage(0, [], 0));
        PortfolioAdvisoryPlan modulePlan = new([], [], [], 40, new PortfolioResourceUsage(0, [], 0));
        IReadOnlyList<PortfolioOptionAssessment> options =
        [
            new(
                "shared-module:fix",
                RemediationCausalLayer.SharedModule,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                modulePlan,
                []),
            new(
                "resource:patch-b",
                RemediationCausalLayer.Resource,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                resourcePlan with { ModeledCoveragePoints = 10 },
                []),
            new(
                "resource:patch-a",
                RemediationCausalLayer.Resource,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                resourcePlan,
                []),
            new(
                "guardrail:policy",
                RemediationCausalLayer.Guardrail,
                PortfolioOptionStatus.PrerequisiteFailed,
                null,
                []),
        ];

        IReadOnlyList<string> gaps = ["concentration_definite:dns|service-a,service-b"];

        List<string> alternatives =
            SystemicRootCausePortfolioLowerConcentrationAlternatives.SelectReadyOptionIds(options, gaps, []);

        alternatives.Should().Equal("resource:patch-a", "resource:patch-b");
    }

    [Fact]
    public void SelectReadyOptionIds_prefers_fewer_hotspot_action_overlap_when_deltas_bound()
    {
        PortfolioAdvisoryPlan lowOverlap = new(["action-a"], [], [], 10, new PortfolioResourceUsage(0, [], 0));
        PortfolioAdvisoryPlan highOverlap = new(["dns-shared", "action-b"], [], [], 15, new PortfolioResourceUsage(0, [], 0));
        IReadOnlyList<PortfolioOptionAssessment> options =
        [
            new(
                "resource:high",
                RemediationCausalLayer.Resource,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                highOverlap,
                []),
            new(
                "resource:low",
                RemediationCausalLayer.Resource,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                lowOverlap,
                []),
        ];

        List<SystemicRootCausePortfolioConcentrationContingencyDelta> deltas =
        [
            new()
            {
                UnavailableDependencyIds = ["dns-shared"],
                DefiniteNewCriticalOutages = ["service-a"],
            },
        ];

        IReadOnlyList<string> gaps = ["concentration_definite:dns-shared:service-a"];

        List<string> alternatives =
            SystemicRootCausePortfolioLowerConcentrationAlternatives.SelectReadyOptionIds(options, gaps, deltas);

        alternatives.Should().Equal("resource:low", "resource:high");
    }

    [Fact]
    public void SelectReadyOptionIds_empty_when_not_blocked()
    {
        IReadOnlyList<string> gaps = ["shared_failure_domain_hypothesis:primary+standby"];

        List<string> alternatives =
            SystemicRootCausePortfolioLowerConcentrationAlternatives.SelectReadyOptionIds([], gaps, []);

        alternatives.Should().BeEmpty();
    }
}