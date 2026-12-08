using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>Pinned synthetic Azure inventory snapshots for FND-187 / FND-193 assurance (ranker-independent).</summary>
internal static class AiAgentExposureSyntheticSnapshots
{
    public static readonly Guid PinnedSnapshotId = Guid.Parse("a1870000-0000-4000-8000-000000000187");
    public static readonly Guid PinnedTenantId = Guid.Parse("a1870001-0001-4001-8001-000000000187");

    public static readonly Guid PinnedAiWorkloadCloudResourceId =
        Guid.Parse("a1900000-0000-4000-8000-000000000190");

    public const string SubscriptionId = "11111111-1111-1111-1111-111111111111";
    public const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";
    public const string StorageArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
    public const string SearchArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Search/searchServices/search1";
    public const string SubnetArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/workload";
    public const string LogAnalyticsArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/logs1";
    public const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";
    public const string ManagedIdentityPrincipalId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    public const string BlobReaderRole =
        "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/2a2b9908-6ea1-4ae2-8e65-a410df84e7dd";

    public static AzureInventorySnapshotDetailReadModel ReadReachFromAiWorkloadIdentity()
    {
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        Guid cognitiveRowId = Guid.NewGuid();
        string managedIdentityPrincipalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = PinnedSnapshotId,
                TenantId = PinnedTenantId,
                SubscriptionId = SubscriptionId,
            },
            Resources =
            [
                Resource(storageRowId, StorageArm, "Microsoft.Storage/storageAccounts", Guid.NewGuid()),
                Resource(managedIdentityRowId, ManagedIdentityArm, "Microsoft.ManagedIdentity/userAssignedIdentities"),
                Resource(
                    cognitiveRowId,
                    CognitiveArm,
                    "Microsoft.CognitiveServices/accounts",
                    PinnedAiWorkloadCloudResourceId),
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = managedIdentityRowId,
                    PropertyKey = "principalId",
                    PropertyValue = ManagedIdentityPrincipalId,
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = ManagedIdentityPrincipalId,
                    Scope = StorageArm,
                    RoleDefinitionId = BlobReaderRole,
                },
            ],
            Relationships =
            [
                Relationship(CognitiveArm, ManagedIdentityArm, GraphEdgeTypes.UsesIdentity),
                Relationship(managedIdentityPrincipalNode, StorageArm, GraphEdgeTypes.HasRole),
                Relationship(managedIdentityPrincipalNode, StorageArm, GraphEdgeTypes.CanRead, ProvenanceKind.DerivedFact),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel AiWorkloadIdentityWithoutRole()
    {
        AzureInventorySnapshotDetailReadModel withRole = ReadReachFromAiWorkloadIdentity();

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = withRole.Header,
            Resources = withRole.Resources,
            Properties = withRole.Properties,
            RoleAssignments = [],
            Relationships = withRole.Relationships
                .Where(relationship => relationship.RelationshipType == GraphEdgeTypes.UsesIdentity)
                .ToList(),
        };
    }

    public static AzureInventorySnapshotDetailReadModel StorageAccountOnly()
    {
        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = PinnedSnapshotId,
                TenantId = PinnedTenantId,
            },
            Resources =
            [
                Resource(Guid.NewGuid(), StorageArm, "Microsoft.Storage/storageAccounts", Guid.NewGuid()),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel SearchWriteViaManagedIdentity()
    {
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);
        Guid managedIdentityRowId = Guid.NewGuid();
        const string searchContributorRole =
            "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/b24988ac-6180-42a0-ab88-20f7382dd24c";

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources =
            [
                Resource(Guid.NewGuid(), SearchArm, "Microsoft.Search/searchServices", Guid.NewGuid()),
                Resource(managedIdentityRowId, ManagedIdentityArm, "Microsoft.ManagedIdentity/userAssignedIdentities"),
                Resource(Guid.NewGuid(), CognitiveArm, "Microsoft.CognitiveServices/accounts"),
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = managedIdentityRowId,
                    PropertyKey = "principalId",
                    PropertyValue = ManagedIdentityPrincipalId,
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = ManagedIdentityPrincipalId,
                    Scope = SearchArm,
                    RoleDefinitionId = searchContributorRole,
                },
            ],
            Relationships =
            [
                Relationship(CognitiveArm, ManagedIdentityArm, GraphEdgeTypes.UsesIdentity),
                Relationship(principalNode, SearchArm, GraphEdgeTypes.HasRole, ProvenanceKind.ObservedFact),
                Relationship(principalNode, SearchArm, GraphEdgeTypes.CanWrite, ProvenanceKind.DerivedFact),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel SearchReadOnlyViaManagedIdentity()
    {
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources = [Resource(Guid.NewGuid(), SearchArm, "Microsoft.Search/searchServices")],
            Relationships =
            [
                Relationship(principalNode, SearchArm, GraphEdgeTypes.CanRead, ProvenanceKind.DerivedFact),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel LinkedBackingStorageWriteViaManagedIdentity()
    {
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources =
            [
                Resource(Guid.NewGuid(), SearchArm, "Microsoft.Search/searchServices"),
                Resource(Guid.NewGuid(), StorageArm, "Microsoft.Storage/storageAccounts"),
            ],
            Relationships =
            [
                Relationship(SearchArm, StorageArm, GraphEdgeTypes.DependsOn),
                Relationship(principalNode, StorageArm, GraphEdgeTypes.CanWrite, ProvenanceKind.DerivedFact),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel UnlinkedStorageWriteViaManagedIdentity()
    {
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources = [Resource(Guid.NewGuid(), StorageArm, "Microsoft.Storage/storageAccounts")],
            Relationships =
            [
                Relationship(principalNode, StorageArm, GraphEdgeTypes.CanWrite, ProvenanceKind.DerivedFact),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel AiWorkloadSearchReadWithUnrestrictedEgress()
    {
        Guid managedIdentityRowId = Guid.NewGuid();
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);
        const string searchReaderRole =
            "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/acdd72a7-3385-48ef-bd42-f60684581c14";

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources =
            [
                Resource(Guid.NewGuid(), SearchArm, "Microsoft.Search/searchServices", Guid.NewGuid()),
                Resource(managedIdentityRowId, ManagedIdentityArm, "Microsoft.ManagedIdentity/userAssignedIdentities"),
                Resource(Guid.NewGuid(), CognitiveArm, "Microsoft.CognitiveServices/accounts"),
                Resource(Guid.NewGuid(), SubnetArm, "Microsoft.Network/virtualNetworks/subnets"),
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = managedIdentityRowId,
                    PropertyKey = "principalId",
                    PropertyValue = ManagedIdentityPrincipalId,
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = ManagedIdentityPrincipalId,
                    Scope = SearchArm,
                    RoleDefinitionId = searchReaderRole,
                },
            ],
            Relationships =
            [
                Relationship(CognitiveArm, ManagedIdentityArm, GraphEdgeTypes.UsesIdentity),
                Relationship(principalNode, SearchArm, GraphEdgeTypes.HasRole, ProvenanceKind.ObservedFact),
                Relationship(principalNode, SearchArm, GraphEdgeTypes.CanRead, ProvenanceKind.DerivedFact),
                Relationship(CognitiveArm, SubnetArm, GraphEdgeTypes.ConnectsTo),
                Relationship(
                    SubnetArm,
                    SecureNowArchitectConstants.InternetEgressNodeId,
                    SecureNowArchitectConstants.UnrestrictedEgressHopEdgeType,
                    ProvenanceKind.DeterministicInference),
            ],
        };
    }

    public static AzureInventorySnapshotDetailReadModel SearchWriteWithIndexAclEvidence()
    {
        Guid searchRowId = Guid.NewGuid();
        string principalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = PinnedSnapshotId, TenantId = PinnedTenantId },
            Resources = [Resource(searchRowId, SearchArm, "Microsoft.Search/searchServices")],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = searchRowId,
                    PropertyKey = "disableLocalAuth",
                    PropertyValue = "false",
                },
            ],
            Relationships =
            [
                Relationship(principalNode, SearchArm, GraphEdgeTypes.CanWrite, ProvenanceKind.DerivedFact),
            ],
        };
    }

    private static AzureInventoryResourceRecord Resource(
        Guid rowId,
        string arm,
        string type,
        Guid? cloudResourceId = null) =>
        new()
        {
            ResourceRowId = rowId,
            SnapshotId = PinnedSnapshotId,
            TenantId = PinnedTenantId,
            AzureResourceId = arm,
            ResourceType = type,
            CloudResourceId = cloudResourceId,
        };

    private static AzureInventoryResourceRelationshipReadModel Relationship(
        string from,
        string to,
        string relationshipType,
        ProvenanceKind provenance = ProvenanceKind.ObservedFact) =>
        new()
        {
            FromAzureResourceId = from,
            ToAzureResourceId = to,
            RelationshipType = relationshipType,
            ProvenanceKind = provenance,
        };
}