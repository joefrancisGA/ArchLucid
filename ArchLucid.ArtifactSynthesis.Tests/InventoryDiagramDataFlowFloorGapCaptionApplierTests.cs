using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Interfaces;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Renderers;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryDiagramDataFlowFloorGapCaptionApplierTests
{
    [Fact]
    public void Data_flow_compile_appends_insufficient_evidence_captions_for_unpainted_floor_evidence()
    {
        const string externalNodeId = "adf-external:factory:sql-linked";
        const string factoryId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";
        const string storageId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        GraphNode externalSource = new()
        {
            NodeId = externalNodeId,
            NodeType = "ExternalSource",
            Label = "sql-linked",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["arm.id"] = $"{factoryId}/linkedServices/sql-linked",
                ["arm.type"] = "Microsoft.DataFactory/factories/linkedservices",
                [AzureInventoryAdfExternalSourceNodeFactory.ExternalSourcePropertyKey] =
                    AzureInventoryAdfExternalSourceNodeFactory.ExternalSourcePropertyValue,
            },
        };

        GraphNode factory = new()
        {
            NodeId = "node-factory",
            NodeType = "Microsoft.DataFactory/factories",
            Label = "adf1",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["arm.id"] = factoryId,
                ["arm.type"] = "Microsoft.DataFactory/factories",
            },
        };

        GraphNode storage = new()
        {
            NodeId = "node-storage",
            NodeType = "Microsoft.Storage/storageAccounts",
            Label = "sa1",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["arm.id"] = storageId,
                ["arm.type"] = "Microsoft.Storage/storageAccounts",
            },
        };

        GraphEdge writeEdge = new()
        {
            EdgeId = "edge-write",
            FromNodeId = factory.NodeId,
            ToNodeId = storage.NodeId,
            EdgeType = AzureInventoryRelationshipAssociationTypes.AdfWritesTo,
            Label = AzureInventoryRelationshipAssociationTypes.AdfWritesTo,
            Weight = 1,
            ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
        };

        GraphSnapshot graph = new()
        {
            Nodes = [externalSource, factory, storage],
            Edges = [writeEdge],
        };

        IDiagramAstFromGraphCompiler compiler = new DiagramAstFromGraphCompiler();
        DiagramAst ast = compiler.Compile(graph, DiagramMode.DataFlow);

        ast.CaptionLines.Should().Contain(
            line =>
                line.StartsWith(AzureInventoryDataFlowFloorCaptions.InsufficientEvidence, StringComparison.Ordinal)
                && line.Contains("source card", StringComparison.OrdinalIgnoreCase));

        string mermaid = new MermaidDiagramRenderer().Render(ast);

        mermaid.Should().Contain(
            AzureInventoryDataFlowFloorCaptions.InsufficientEvidence,
            "Mermaid export must surface floor gap captions as honesty comments");
        mermaid.Should().Contain("source card", "Mermaid comment should name the missing floor item kind");
    }

    [Fact]
    public void Data_flow_compile_appends_store_reaching_hop_caption_when_pe_path_unpainted()
    {
        const string peId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        GraphNode pe = new()
        {
            NodeId = "node-pe",
            NodeType = "Microsoft.Network/privateEndpoints",
            Label = "pe1",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["arm.id"] = peId,
                ["arm.type"] = "Microsoft.Network/privateEndpoints",
            },
        };

        GraphNode storage = new()
        {
            NodeId = "node-storage",
            NodeType = "Microsoft.Storage/storageAccounts",
            Label = "sa1",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["arm.id"] = storageId,
                ["arm.type"] = "Microsoft.Storage/storageAccounts",
            },
        };

        GraphEdge reachEdge = new()
        {
            EdgeId = "edge-reach",
            FromNodeId = "node-pe",
            ToNodeId = storage.NodeId,
            EdgeType = AzureInventoryRelationshipAssociationTypes.PeReachableTarget,
            Label = AzureInventoryRelationshipAssociationTypes.PeReachableTarget,
            Weight = 1,
            ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
        };

        GraphSnapshot graph = new()
        {
            Nodes = [pe, storage],
            Edges = [reachEdge],
        };

        DiagramAst ast = new()
        {
            Nodes =
            [
                new DiagramNode
                {
                    NodeId = "canvas-storage",
                    SeedNodeId = storage.NodeId,
                    ArmResourceId = storageId,
                    Label = storage.Label,
                },
            ],
        };

        InventoryDiagramDataFlowFloorGapCaptionApplier.Apply(
            ast,
            graph,
            paintedGraphNodeIds: new HashSet<string>(StringComparer.Ordinal) { storage.NodeId });

        ast.CaptionLines.Should().Contain(
            line =>
                line.StartsWith(AzureInventoryDataFlowFloorCaptions.InsufficientEvidence, StringComparison.Ordinal)
                && line.Contains("store-reaching hop", StringComparison.OrdinalIgnoreCase));
    }
}