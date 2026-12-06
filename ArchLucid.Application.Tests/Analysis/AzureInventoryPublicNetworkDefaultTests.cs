using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings.ProseAssumption;
using ArchLucid.Core.Findings;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class AzureInventoryPublicNetworkDefaultTests
{
    [Theory]
    [InlineData("resourceType", "Microsoft.Sql/servers", null, false)]
    [InlineData("resourceType", null, null, false)]
    [InlineData("resourceType", "Microsoft.Storage/storageAccounts/blobServices", null, false)]
    [InlineData("resourceType", "Microsoft.Storage/storageAccounts", null, true)]
    [InlineData("type", "microsoft.storage/storageaccounts", null, true)]
    [InlineData("resourceType", "Microsoft.Sql/servers", "Enabled", true)]
    [InlineData("resourceType", "Microsoft.Sql/servers", "Disabled", false)]
    public void Only_storage_accounts_default_to_enabled_when_azure_inventory_omits_public_access(
        string resourceTypeKey, string? resourceType, string? observedPublicNetworkAccess, bool expectedEnabled)
    {
        const string scope = "/subscriptions/sub/resourceGroups/rg/providers/";
        string resourceId = scope + (resourceType ?? "Microsoft.Storage/storageAccounts") + "/example-resource";
        Dictionary<string, string> properties = new();
        if (observedPublicNetworkAccess is not null)
            properties["publicNetworkAccess"] = observedPublicNetworkAccess;

        Dictionary<string, object> resource = new()
        {
            ["resourceId"] = resourceId,
            ["properties"] = properties,
        };
        if (resourceType is not null)
            resource[resourceTypeKey] = resourceType;

        string resourcesJson = JsonSerializer.Serialize(new[] { resource });
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "resource-1",
                    NodeType = GraphNodeTypes.TopologyResource,
                    Label = "Example resource",
                    Properties = new Dictionary<string, string>
                    {
                        ["resourceId"] = resourceId,
                        ["tf.public_network_access"] = "Disabled",
                    },
                },
            ],
        };
        ProseAssumptionCandidate candidate = new()
        {
            Statement = "Public network access is disabled.",
            DocumentPath = "architecture.md",
            LineNumber = 1,
            QuotedSpan = "Public network access is disabled",
            LogicalPropertyName = DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess,
            ImpliedPropertyValue = "Disabled",
        };
        ProseAssumptionCandidate enabledCandidate = new()
        {
            Statement = "Public network access is enabled.",
            DocumentPath = "architecture.md",
            LineNumber = 2,
            QuotedSpan = "Public network access is enabled",
            LogicalPropertyName = DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess,
            ImpliedPropertyValue = "Enabled",
        };

        var declarations = DeclarationInventoryContradictionAnalyzer.Analyze(
            InventoryTopologyCloudProvider.Azure, resourcesJson, graph);
        var prose = ProseAssumptionContradictionPass.Analyze(
            InventoryTopologyCloudProvider.Azure, resourcesJson, graph, [candidate], maxFindings: 1);
        bool corroborated = ProseAssumptionContradictionPass.HasConsistentInventoryMatch(
            InventoryTopologyCloudProvider.Azure, resourcesJson, graph, enabledCandidate);

        Assert.Equal(expectedEnabled ? 1 : 0, declarations.Count);
        Assert.Equal(expectedEnabled ? 1 : 0, prose.Count);
        Assert.Equal(expectedEnabled, corroborated);
        if (expectedEnabled)
        {
            Assert.Equal("Enabled", declarations[0].InventoryValue);
            Assert.Equal("Enabled", prose[0].InventoryValue);
        }
    }
}
