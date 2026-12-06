using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowArchitect;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryReachabilityPublicAccessNormalizationTests
{
    private const string StorageType = "Microsoft.Storage/storageAccounts";
    private const string StorageId = "/subscriptions/sub/resourceGroups/rg/providers/" + StorageType + "/sa1";
    private const string ApprovedConnection =
        """[{"id":"connection1","properties":{"privateLinkServiceConnectionState":{"status":"Approved"}}}]""";

    [Theory]
    [InlineData("Disabled", "Enabled", false, false, false)]
    [InlineData("Enabled", "Disabled", false, false, false)]
    [InlineData(null, "Enabled", true, false, false)]
    [InlineData("Enabled", "Enabled", true, false, false)]
    [InlineData("Disabled", "Disabled", true, false, false)]
    [InlineData("Enabled", " enabled ", false, true, false)]
    [InlineData("Disabled", "Disabled", false, false, true)]
    public void Public_access_requires_consistent_unredacted_rows(
        string? first, string second, bool secondRedacted, bool expectedPublic, bool expectedPrivateOnly)
    {
        AzureInventoryResourceRecord resource = Resource(StorageId);
        List<AzureInventoryResourcePropertyReadModel> properties =
        [
            Property(resource, "privateEndpointConnections", ApprovedConnection),
        ];
        if (first is not null)
            properties.Add(Property(resource, "publicNetworkAccess", first));
        properties.Add(Property(resource, "PUBLICNETWORKACCESS", second, secondRedacted));

        InventoryReachabilityPathGraphSnapshot graph = Build([resource], properties);

        Assert.Equal(expectedPublic, HasPublicEdge(graph));
        Assert.Equal(expectedPrivateOnly, graph.PrivateEndpointOnlyArmIds.Contains(StorageId));
    }

    [Theory]
    [InlineData("Disabled", false, false)]
    [InlineData("Enabled", true, false)]
    [InlineData("Enabled", false, true)]
    public void Duplicate_resource_rows_cannot_hide_uncertainty_about_the_same_arm_id(
        string secondAccess, bool redacted, bool expectedPublic)
    {
        AzureInventoryResourceRecord first = Resource(StorageId);
        AzureInventoryResourceRecord second = Resource(StorageId.ToUpperInvariant());

        InventoryReachabilityPathGraphSnapshot graph = Build([first, second],
        [
            Property(first, "publicNetworkAccess", "Enabled"),
            Property(second, "publicNetworkAccess", secondAccess, redacted),
            Property(first, "properties.enablePublicNetworkAccess", "true"),
            Property(second, "properties.enablePublicNetworkAccess", "true"),
        ]);

        Assert.Equal(expectedPublic, HasPublicEdge(graph));
    }

    private static bool HasPublicEdge(InventoryReachabilityPathGraphSnapshot graph) =>
        graph.OutgoingEdges.TryGetValue(SecureNowArchitectConstants.InternetPublicExposureNodeId, out var edges)
        && edges.Any(edge => string.Equals(StorageId, edge.ToNodeId, StringComparison.OrdinalIgnoreCase)
            && edge.EdgeType == SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType
            && edge.ProvenanceKind == ProvenanceKind.ObservedFact);

    private static InventoryReachabilityPathGraphSnapshot Build(
        IReadOnlyList<AzureInventoryResourceRecord> resources,
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties) =>
        InventoryReachabilityPathGraph.Build(new()
        {
            Header = new AzureInventorySnapshotRecord(),
            Resources = resources,
            Properties = properties,
        });

    private static AzureInventoryResourceRecord Resource(string armId) =>
        new() { ResourceRowId = Guid.NewGuid(), AzureResourceId = armId, ResourceType = StorageType };

    private static AzureInventoryResourcePropertyReadModel Property(
        AzureInventoryResourceRecord resource, string key, string value, bool redacted = false) =>
        new() { ResourceRowId = resource.ResourceRowId, PropertyKey = key, PropertyValue = value, IsRedacted = redacted };
}
