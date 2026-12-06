using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowArchitect;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryReachabilityPathGraphTests
{
    [Theory]
    [InlineData("Enabled", "false", false)]
    [InlineData("Disabled", "true", false)]
    [InlineData("Enabled", "", false)]
    [InlineData("Disabled", "false", false)]
    [InlineData(null, null, false)]
    [InlineData("Enabled", null, true)]
    [InlineData("Enabled", "true", true)]
    public void Build_adds_an_observed_internet_edge_only_for_unambiguous_public_access(
        string? publicNetworkAccess, string? enablePublicNetworkAccess, bool expectedEdge)
    {
        const string resourceType = "Microsoft.Storage/storageAccounts";
        const string resourceId = "/subscriptions/sub/resourceGroups/rg/providers/" + resourceType + "/sa1";
        Guid rowId = Guid.NewGuid();
        List<AzureInventoryResourcePropertyReadModel> properties = [];
        AddProperty("publicNetworkAccess", publicNetworkAccess);
        AddProperty("properties.enablePublicNetworkAccess", enablePublicNetworkAccess);
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = rowId,
                    AzureResourceId = resourceId,
                    ResourceType = resourceType,
                },
            ],
            Properties = properties,
        };

        InventoryReachabilityPathGraphSnapshot graph = InventoryReachabilityPathGraph.Build(snapshot);

        const string internet = SecureNowArchitectConstants.InternetPublicExposureNodeId;
        if (!expectedEdge)
        {
            Assert.DoesNotContain(internet, graph.OutgoingEdges.Keys);
            Assert.Empty(graph.PublicNetworkAccessArmIds);
            return;
        }

        Assert.Equal(resourceId, Assert.Single(graph.PublicNetworkAccessArmIds));
        PrivilegePathEdge edge = Assert.Single(graph.OutgoingEdges[internet]);
        Assert.Equal(internet, edge.FromNodeId);
        Assert.Equal(resourceId, edge.ToNodeId);
        Assert.Equal(SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType, edge.EdgeType);
        Assert.Equal(ProvenanceKind.ObservedFact, edge.ProvenanceKind);

        void AddProperty(string key, string? value)
        {
            if (value is not null)
            {
                properties.Add(new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = rowId,
                    PropertyKey = key,
                    PropertyValue = value,
                });
            }
        }
    }
}
