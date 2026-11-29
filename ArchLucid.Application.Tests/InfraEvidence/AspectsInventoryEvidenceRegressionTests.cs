using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Branding;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AspectsInventoryEvidenceRegressionTests
{
    [Theory]
    [InlineData("enablePublicNetworkAccess", "false", false)]
    [InlineData("enablePublicNetworkAccess", "true", true)]
    [InlineData("publicNetworkAccess", "Disabled", false)]
    [InlineData("publicNetworkAccess", "Enabled", true)]
    public void Public_exposure_respects_boolean_and_enum_values(string property, string value, bool expected)
    {
        Assert.Equal(expected, AzureInventoryDiffHeuristics.IsPublicExposureProperty(property, value));
    }

    [Fact]
    public void Closing_public_access_remains_a_network_change_without_claiming_public_exposure()
    {
        const string property = "enablePublicNetworkAccess";
        AzureInventoryChangeType changeType = AzureInventoryDiffHeuristics.ClassifyPropertyChange(
            property, "true", "false", "Microsoft.KeyVault/vaults");

        Assert.Equal(AzureInventoryChangeType.NetworkExposureChanged, changeType);
        Assert.False(AzureInventoryDriftClassifier.IsPotentiallyDangerous(new AzureInventoryChangeRecord
        {
            ChangeType = changeType,
            Property = property,
            OldValue = "true",
            NewValue = "false",
        }));
    }

    [Theory]
    [InlineData(AzureInventoryAdfLinkedServiceCollectionStatus.Forbidden, false, 0)]
    [InlineData(AzureInventoryAdfLinkedServiceCollectionStatus.Forbidden, true, 0)]
    [InlineData(AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded, false, 1)]
    [InlineData(AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded, true, 1)]
    public void Messaging_forwarding_only_uses_successfully_collected_targets(
        string targetStatus, bool deadLetter, int expected)
    {
        const string namespaceId = "/subscriptions/sub/resourcegroups/rg/providers/microsoft.servicebus/namespaces/test";
        const string sourceId = namespaceId + "/queues/incoming";
        const string targetId = namespaceId + "/queues/archive";
        AzureInventoryMessagingAssociationRow[] rows =
        [
            new()
            {
                ParentResourceId = namespaceId,
                ChildResourceId = sourceId,
                ChildName = "incoming",
                ChildType = AzureInventoryMessagingAssociationTypes.ServiceBusQueue,
                CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
                ForwardToName = deadLetter ? null : "archive",
                ForwardDeadLetteredMessagesToName = deadLetter ? "archive" : null,
            },
            new()
            {
                ParentResourceId = namespaceId,
                ChildResourceId = targetId,
                ChildName = "archive",
                ChildType = AzureInventoryMessagingAssociationTypes.ServiceBusQueue,
                CollectionStatus = targetStatus,
            },
        ];

        List<AzureInventoryResourceRelationshipWrite> relationships = [];
        AzureInventoryMessagingAssociationEdgeMapper.MapAssociations(rows, relationships, [], []);

        Assert.Equal(expected, relationships.Count(r =>
            r.FromAzureResourceId == sourceId && r.ToAzureResourceId == targetId));
    }

    [Fact]
    public void Node_pools_are_linked_only_within_their_subscription()
    {
        const string group = "shared-node-group";
        const string clusterA = "/subscriptions/sub-a/resourcegroups/cluster-rg/providers/microsoft.containerservice/managedclusters/a";
        const string clusterB = "/subscriptions/sub-b/resourcegroups/cluster-rg/providers/microsoft.containerservice/managedclusters/b";
        const string poolA = $"/subscriptions/sub-a/resourcegroups/{group}/providers/microsoft.compute/virtualmachinescalesets/a";
        const string poolB = $"/subscriptions/sub-b/resourcegroups/{group}/providers/microsoft.compute/virtualmachinescalesets/b";
        const string orphan = $"/subscriptions/sub-c/resourcegroups/{group}/providers/microsoft.compute/virtualmachinescalesets/c";

        AzureExtractorExtendedResourceRow[] resources =
        [
            Cluster(clusterA, group),
            Cluster(clusterB, group),
            ScaleSet(poolA),
            ScaleSet(poolB),
            ScaleSet(orphan),
        ];
        List<AzureInventoryResourceRelationshipWrite> relationships = [];
        AzureInventoryVmssToManagedClusterEdgeMapper.MapNodePools(resources, relationships, []);

        Assert.Equal(2, relationships.Count);
        Assert.Contains(relationships, r => r.FromAzureResourceId == poolA && r.ToAzureResourceId == clusterA);
        Assert.Contains(relationships, r => r.FromAzureResourceId == poolB && r.ToAzureResourceId == clusterB);
    }

    [Fact]
    public void Upload_rejects_a_damaged_png_signature()
    {
        byte[] prefix = [0x89, 0x50, 0x4E, 0x47, 0x00, 0x00, 0x00, 0x00];

        Assert.False(BrandAssetUploadValidator.Validate(prefix, "damaged.png").Succeeded);
    }

    private static AzureExtractorExtendedResourceRow Cluster(string id, string group) => new()
    {
        AzureResourceId = id,
        ResourceType = "Microsoft.ContainerService/managedClusters",
        Properties = new Dictionary<string, string> { ["nodeResourceGroup"] = group },
    };

    private static AzureExtractorExtendedResourceRow ScaleSet(string id) => new()
    {
        AzureResourceId = id,
        ResourceType = "Microsoft.Compute/virtualMachineScaleSets",
    };
}
