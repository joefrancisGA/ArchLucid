using ArchLucid.Application.Governance;
using ArchLucid.Application.OperationalDependencies;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceOperationalDependencyExpansionTests
{
    [Fact]
    public void Expand_adds_reverse_dependents_and_forward_edges_for_graph_nodes()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencyGraph graph = new(
            scope,
            new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", null),
            [
                new OperationalDependencyNode("svc-a", "A", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
                new OperationalDependencyNode("svc-b", "B", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
                new OperationalDependencyNode("data-c", "C", OperationalDependencyNodeKind.Data, OperationalDependencyCriticality.Standard),
            ],
            [
                new OperationalDependencyEdge(
                    "svc-a", "data-c", OperationalDependencyKind.Data,
                    new OperationalDependencySemantics(), new OperationalDependencyEvidence(
                        new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), null, null),
                        "k1", "depends", null, null)),
                new OperationalDependencyEdge(
                    "svc-b", "svc-a", OperationalDependencyKind.Service,
                    new OperationalDependencySemantics(), new OperationalDependencyEvidence(
                        new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), null, null),
                        "k2", "depends", null, null)),
            ]);

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet input = new(
            TouchedFindings: [],
            TouchedControls: [],
            TouchedResources: [],
            TouchedSurfaceTokens: ["data-c"],
            CurrentPolicyRevision: null,
            AtTick: 0,
            IncompleteLineage: false);

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet expanded =
            ConditionalRiskAcceptanceRevalidationOperationalDependencyExpansion.Expand(input, graph);

        expanded.TouchedSurfaceTokens.Should().Contain(["data-c", "svc-a", "svc-b"]);
    }
}