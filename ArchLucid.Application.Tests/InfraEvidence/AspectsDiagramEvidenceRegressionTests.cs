using ArchLucid.Application.InfraEvidence.DiagramReconciliation;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AspectsDiagramEvidenceRegressionTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Inventory_gap_checks_all_drawn_aliases_but_ignores_removed_edges(bool removed, bool expectedGap)
    {
        Guid vm = Guid.Parse("10000000-0000-0000-0000-000000000001");
        Guid nic = Guid.Parse("10000000-0000-0000-0000-000000000002");
        ArchitectureDiagramModelRecord diagram = new()
        {
            Edges = [new() { Id = "connection", SourceId = "nic", TargetId = "vm-first", Removed = removed }],
        };
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Relationships =
            [
                new() { FromAzureResourceId = "/vm", ToAzureResourceId = "/nic",
                    RelationshipType = AzureInventoryRelationshipAssociationTypes.VmToNic },
            ],
        };
        List<DiagramInfrastructureEdgeGapRow> gaps = DiagramInfrastructureEdgeGapMatcher.MatchEdgeGaps(
            diagram,
            snapshot,
            [
                Match("vm-first", "/vm", vm),
                Match("vm-second", "/vm", vm),
                Match("nic", "/nic", nic),
            ]);

        if (expectedGap)
        {
            Assert.Equal(DiagramInfrastructureEdgeGapKinds.PresentNotDrawn, Assert.Single(gaps).GapKind);
        }
        else
        {
            Assert.Empty(gaps);
        }
    }

    [Theory]
    [InlineData("sub-a", true)]
    [InlineData("SUB-A", true)]
    [InlineData("sub-b", false)]
    public void Collocation_guess_requires_same_subscription_and_group(string storageSubscription, bool expectedEdge)
    {
        string factoryId = "/subscriptions/sub-a/resourceGroups/shared/providers/Microsoft.DataFactory/factories/factory";
        string storageId = $"/subscriptions/{storageSubscription}/resourceGroups/SHARED/providers/Microsoft.Storage/storageAccounts/store";
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Resources =
            [
                new() { AzureResourceId = factoryId, ResourceGroup = "shared", ResourceType = "Microsoft.DataFactory/factories" },
                new() { AzureResourceId = storageId, ResourceGroup = "SHARED", ResourceType = "Microsoft.Storage/storageAccounts" },
            ],
        };
        List<GraphEdge> edges = [];
        Dictionary<string, string> nodeIds = new(StringComparer.OrdinalIgnoreCase)
        {
            [factoryId] = "factory",
            [storageId] = "store",
        };

        AzureInventorySnapshotSameResourceGroupEdgeHydrator.AddMissingCollocationEdges(snapshot, nodeIds, edges, []);

        if (expectedEdge)
        {
            GraphEdge edge = Assert.Single(edges);
            Assert.Equal("factory", edge.FromNodeId);
            Assert.Equal("store", edge.ToNodeId);
            Assert.Equal(GraphEdgeInferenceSources.InventoryAdfLinkedServiceInferred, edge.InferenceSource);
        }
        else
        {
            Assert.Empty(edges);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cross_subscription_hop_with_reused_group_name_requires_evidence(bool cited)
    {
        List<GraphEdge> edges =
        [
            new()
            {
                FromNodeId = "from",
                ToNodeId = "to",
                EdgeType = GraphEdgeTypes.ConnectsTo,
                InferenceSource = cited
                    ? GraphEdgeInferenceSources.InventoryNicSubnet
                    : GraphEdgeInferenceSources.InventoryAdfLinkedServiceInferred,
            },
        ];
        HashSet<string> edgeKeys = ["from|to|" + GraphEdgeTypes.ConnectsTo];

        AzureInventorySnapshotUncitedCollocationPruner.Prune(
            [Node("from", "sub-a"), Node("to", "sub-b")], edges, edgeKeys);

        Assert.Equal(cited ? 1 : 0, edges.Count);
        Assert.Equal(cited ? 1 : 0, edgeKeys.Count);
    }

    private static GraphNode Node(string nodeId, string subscription) => new()
    {
        NodeId = nodeId,
        Properties = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["arm.id"] = $"/subscriptions/{subscription}/resourceGroups/shared/providers/Microsoft.Network/virtualNetworks/{nodeId}",
            ["arm.resourceGroup"] = "shared",
        },
    };

    private static DiagramInfrastructureCorrespondenceRow Match(string node, string armId, Guid cloudId) => new()
    {
        DiagramNodeId = node,
        AzureResourceId = armId,
        CloudResourceId = cloudId,
        MatchKind = DiagramInfrastructureMatchKinds.Confirmed,
    };
}
