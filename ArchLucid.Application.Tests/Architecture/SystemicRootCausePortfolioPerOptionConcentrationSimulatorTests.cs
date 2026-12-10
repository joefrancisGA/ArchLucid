using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioPerOptionConcentrationSimulatorTests
{
    private static readonly Guid ResourceA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ResourceB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid SharedDep = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void Simulate_returns_empty_when_resource_bindings_are_identical()
    {
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex index =
            SystemicRootCausePortfolioLayerOptionResourceBindingIndex.Build(BuildBinding(
                ("option-a", ResourceA),
                ("option-b", ResourceA)));

        List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> result =
            SystemicRootCausePortfolioPerOptionConcentrationSimulator.Simulate(
                BuildAssessments("option-a", "option-b"),
                BuildGraph(),
                [BuildDelta(SharedDep.ToString("D"))],
                index);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Simulate_matches_contingency_only_for_option_touching_dependency()
    {
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex index =
            SystemicRootCausePortfolioLayerOptionResourceBindingIndex.Build(BuildBinding(
                ("option-a", ResourceA),
                ("option-b", ResourceB)));

        OperationalDependencyGraph graph = BuildGraph();
        SystemicRootCausePortfolioConcentrationContingencyDelta delta =
            BuildDelta(SharedDep.ToString("D"));

        List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> result =
            SystemicRootCausePortfolioPerOptionConcentrationSimulator.Simulate(
                BuildAssessments("option-a", "option-b"),
                graph,
                [delta],
                index);

        result.Should().HaveCount(2);
        result.Single(row => row.OptionId == "option-a").MatchedContingencyDeltas.Should().ContainSingle();
        result.Single(row => row.OptionId == "option-b").MatchedContingencyDeltas.Should().BeEmpty();
    }

  private static SystemicRootCausePortfolioProposalBinding BuildBinding(
        params (string OptionId, Guid Resource)[] rows)
    {
        SystemicRootCausePortfolioProposalBinding binding = new();

        foreach ((string optionId, Guid resource) in rows)
        {
            binding.Actions.Add(new SystemicRootCausePortfolioActionDraft
            {
                ProposalKey = optionId,
                ActionKind = "resource",
                LinkedLayerOptionId = optionId,
                TargetCloudResourceId = resource.ToString("D"),
            });
        }

        return binding;
    }

    private static IReadOnlyList<PortfolioOptionAssessment> BuildAssessments(params string[] optionIds) =>
        optionIds
            .Select(id => new PortfolioOptionAssessment(
                id,
                RemediationCausalLayer.Resource,
                PortfolioOptionStatus.ReadyWithinModeledBounds,
                null,
                []))
            .ToList();

    private static SystemicRootCausePortfolioConcentrationContingencyDelta BuildDelta(string dependencyId) =>
        new()
        {
            UnavailableDependencyIds = [dependencyId],
            DefiniteNewCriticalOutages = ["svc-1"],
        };

    private static OperationalDependencyGraph BuildGraph()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(
            OperationalDependencySource.AzureInventory,
            Guid.NewGuid(),
            "v1",
            DateTime.UtcNow);

        OperationalDependencyNode[] nodes =
        [
            new(ResourceA.ToString("D"), "A", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new(ResourceB.ToString("D"), "B", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new(SharedDep.ToString("D"), "Dep", OperationalDependencyNodeKind.Data, OperationalDependencyCriticality.Critical),
        ];

        OperationalDependencyEdge[] edges =
        [
            new(ResourceA.ToString("D"), SharedDep.ToString("D"), OperationalDependencyKind.Data,
                new(OperationalDependencyRequirement.Required), Evidence()),
        ];

        return new OperationalDependencyGraph(scope, stamp, nodes, edges);
    }

    private static OperationalDependencyEvidence Evidence()
    {
        OperationalDependencySnapshot stamp = new(
            OperationalDependencySource.AzureInventory,
            Guid.NewGuid(),
            "v1",
            DateTime.UtcNow);

        return new OperationalDependencyEvidence(stamp, "edge-1", "requires", ProvenanceKind.ObservedFact, null);
    }
}