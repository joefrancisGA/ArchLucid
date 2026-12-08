using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AiAgentExposureRegressionTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    private const string StorageArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

    private const string ManagedIdentityPrincipalId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

    private const string BlobReaderRole =
        "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/2a2b9908-6ea1-4ae2-8e65-a410df84e7dd";

    [Fact]
    public void Privilege_path_from_ai_workload_is_detected_and_storage_without_role_is_not_ai_workload()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildCognitiveManagedIdentityBlobReaderSnapshot();

        AzureAiWorkloadCatalog.List(snapshot).Should().ContainSingle();

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        PrivilegePathCandidate exposurePath = candidates
            .Should()
            .Contain(candidate => AiAgentExposurePathMatcher.PrivilegeCandidateOriginatesFromAiWorkload(candidate, snapshot))
            .Subject;

        exposurePath.Hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.UsesIdentity);
        exposurePath.Hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanRead);

        AzureAiWorkloadClassifier.IsAiWorkloadResourceType("Microsoft.Storage/storageAccounts").Should().BeFalse();
    }

    [Fact]
    public void Cognitive_workload_without_role_assignment_emits_no_ai_privilege_path()
    {
        AzureInventorySnapshotDetailReadModel withRole = BuildCognitiveManagedIdentityBlobReaderSnapshot();
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = withRole.Header,
            Resources = withRole.Resources,
            Properties = withRole.Properties,
            Relationships = withRole.Relationships
                .Where(relationship => relationship.RelationshipType == GraphEdgeTypes.UsesIdentity)
                .ToList(),
            RoleAssignments = [],
        };

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        candidates
            .Should()
            .NotContain(candidate => AiAgentExposurePathMatcher.PrivilegeCandidateOriginatesFromAiWorkload(candidate, snapshot));
    }

    [Fact]
    public void Retrieval_store_write_matcher_detects_can_write_to_search_service()
    {
        const string searchArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Search/searchServices/search1";

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid(), TenantId = Guid.NewGuid() },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = searchArm,
                    ResourceType = "Microsoft.Search/searchServices",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId),
                    ToAzureResourceId = searchArm,
                    RelationshipType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };

        PrivilegePathCandidate candidate = new()
        {
            Hops =
            [
                new PrivilegePathEdge
                {
                    FromNodeId = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId),
                    ToNodeId = searchArm,
                    EdgeType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot).Should().BeTrue();
    }

    private static AzureInventorySnapshotDetailReadModel BuildCognitiveManagedIdentityBlobReaderSnapshot()
    {
        Guid cognitiveRowId = Guid.NewGuid();
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        string managedIdentityPrincipalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid(), TenantId = Guid.NewGuid() },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = cognitiveRowId,
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = Guid.NewGuid(),
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = StorageArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = Guid.NewGuid(),
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = managedIdentityRowId,
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                },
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
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = CognitiveArm,
                    ToAzureResourceId = ManagedIdentityArm,
                    RelationshipType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageArm,
                    RelationshipType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };
    }
}