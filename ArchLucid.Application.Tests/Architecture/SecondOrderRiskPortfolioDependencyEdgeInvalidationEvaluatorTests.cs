using ArchLucid.Application.Architecture;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluatorTests
{
    private static readonly Guid ScopedResource = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid DroppedResource = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SharedDependency = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public void Evaluate_emits_edge_invalidation_when_dropped_dependent_couples_to_scoped_dependency()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = BuildAdvisory();
        OperationalDependencyGraph graph = BuildGraph(
        [
            new OperationalDependencyEdge(
                DroppedResource.ToString("D"),
                SharedDependency.ToString("D"),
                OperationalDependencyKind.Data,
                new(OperationalDependencyRequirement.Required),
                Evidence()),
            new OperationalDependencyEdge(
                ScopedResource.ToString("D"),
                SharedDependency.ToString("D"),
                OperationalDependencyKind.Data,
                new(OperationalDependencyRequirement.Required),
                Evidence()),
        ]);

        SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Result result =
            SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Evaluate(advisory, graph);

        result.AdvisoryGaps.Should()
            .Contain(
                $"portfolio_dependency_edge_invalidation:{DroppedResource:D}:{SharedDependency:D}".ToLowerInvariant());
        result.EvidenceGaps.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_evidence_gap_when_dropped_resources_never_touch_graph_edges()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = BuildAdvisory();
        OperationalDependencyGraph graph = BuildGraph(
        [
            new OperationalDependencyEdge(
                ScopedResource.ToString("D"),
                SharedDependency.ToString("D"),
                OperationalDependencyKind.Data,
                new(OperationalDependencyRequirement.Required),
                Evidence()),
        ]);

        SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Result result =
            SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Evaluate(advisory, graph);

        result.AdvisoryGaps.Should().BeEmpty();
        result.EvidenceGaps.Should().Contain("portfolio_dependency_edge_unmapped_for_dropped_resources");
    }

    private static SystemicRootCauseRemediationAdvisoryResponse BuildAdvisory() =>
        new()
        {
            RecommendedOptionId = "shared-module:module-a",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                Actions =
                [
                    new()
                    {
                        LinkedLayerOptionId = "shared-module:module-a",
                        TargetCloudResourceId = ScopedResource.ToString("D"),
                    },
                    new()
                    {
                        LinkedLayerOptionId = "resource:module-b:finding-1",
                        TargetCloudResourceId = DroppedResource.ToString("D"),
                    },
                ],
            },
        };

    private static OperationalDependencyEvidence Evidence()
    {
        OperationalDependencySnapshot stamp = new(
            OperationalDependencySource.AzureInventory,
            Guid.NewGuid(),
            "v1",
            DateTime.UtcNow);

        return new OperationalDependencyEvidence(stamp, "edge-1", "requires", ProvenanceKind.ObservedFact, null);
    }

    private static OperationalDependencyGraph BuildGraph(IReadOnlyList<OperationalDependencyEdge> edges)
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", DateTime.UtcNow);
        OperationalDependencyNode[] nodes =
        [
            new(ScopedResource.ToString("D"), "Scoped", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new(DroppedResource.ToString("D"), "Dropped", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new(SharedDependency.ToString("D"), "Dep", OperationalDependencyNodeKind.Data, OperationalDependencyCriticality.Critical),
        ];

        return new OperationalDependencyGraph(scope, stamp, nodes, edges);
    }
}