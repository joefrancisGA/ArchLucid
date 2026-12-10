using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioPerOptionConcentrationGraphPreviewRunnerTests
{
    private static readonly Guid ResourceA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ResourceB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid SharedDep = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public void Run_returns_empty_when_resource_bindings_match()
    {
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex index =
            SystemicRootCausePortfolioLayerOptionResourceBindingIndex.Build(BuildBinding(
                ("option-a", ResourceA),
                ("option-b", ResourceA)));

        List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> result =
            SystemicRootCausePortfolioPerOptionConcentrationGraphPreviewRunner.Run(
                BuildAssessments("option-a", "option-b"),
                BuildCoupledGraph(),
                BuildContext(),
                index);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Run_reruns_scoped_preview_when_bindings_differ()
    {
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex index =
            SystemicRootCausePortfolioLayerOptionResourceBindingIndex.Build(BuildBinding(
                ("option-a", ResourceA),
                ("option-b", ResourceB)));

        List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> result =
            SystemicRootCausePortfolioPerOptionConcentrationGraphPreviewRunner.Run(
                BuildAssessments("option-a", "option-b"),
                BuildCoupledGraph(),
                BuildContext(),
                index);

        result.Should().HaveCount(2);
        result.Select(row => row.OptionId).Should().BeEquivalentTo(["option-a", "option-b"]);

        SystemicRootCausePortfolioOptionConcentrationGraphPreview optionA =
            result.Single(row => row.OptionId == "option-a");

        SystemicRootCausePortfolioOptionConcentrationGraphPreview optionB =
            result.Single(row => row.OptionId == "option-b");

        optionA.ConcentrationGraphPreview.Should().NotBeNull();
        optionA.ConcentrationAdvisoryGaps.Should().NotBeEmpty();
        optionB.ConcentrationAdvisoryGaps.Should().Contain(gap =>
            gap.StartsWith("concentration_completeness:no_critical_dependency_edges", StringComparison.Ordinal));
    }

    private static PortfolioConcentrationEvaluationContext BuildContext() =>
        new(
            WantsConcentration: true,
            IncludeRecordedConcentrationPreview: true,
            ConcentrationContingencies: [],
            GraphBinding: null,
            ProjectScope: ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            GraphSnapshotId: SnapshotId);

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

    private static OperationalDependencyGraph BuildCoupledGraph()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(
            OperationalDependencySource.AzureInventory,
            SnapshotId,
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
                new(OperationalDependencyRequirement.Required), Evidence(stamp)),
        ];

        return new OperationalDependencyGraph(scope, stamp, nodes, edges);
    }

    private static OperationalDependencyEvidence Evidence(OperationalDependencySnapshot stamp) =>
        new(stamp, "edge-1", "requires", ProvenanceKind.ObservedFact, null);
}