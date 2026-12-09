using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AzureAiWorkloadIdentityBindingsQueryServiceTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

    [Fact]
    public async Task TryListForSnapshotAsync_returns_bindings_when_detail_loads()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid snapshotId = Guid.NewGuid();

        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

        AzureInventorySnapshotDetailReadModel detail = new()
        {
            Header = header,
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = snapshotId,
                    TenantId = scope.TenantId,
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = Guid.NewGuid(),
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
            ],
        };

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        inventory
            .Setup(repository => repository.TryGetSnapshotDetailAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        AzureAiWorkloadIdentityBindingsQueryService service = new(inventory.Object);

        AzureAiWorkloadIdentityBindingsResponse? response =
            await service.TryListForSnapshotAsync(scope, snapshotId, CancellationToken.None);

        response.Should().NotBeNull();
        response!.SnapshotId.Should().Be(snapshotId);
        response.Items.Should().ContainSingle();
        AzureAiWorkloadIdentityBindingSummary item = response.Items.Single();
        item.AzureResourceId.Should().Be(CognitiveArm);
        item.AiWorkloadKind.Should().Be(AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
        item.HasIdentityBinding.Should().BeTrue();
        item.IdentityAzureResourceId.Should().Be(ManagedIdentityArm);
    }

    [Fact]
    public async Task TryListForSnapshotAsync_returns_null_when_header_missing()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid snapshotId = Guid.NewGuid();

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AzureInventorySnapshotRecord?)null);

        AzureAiWorkloadIdentityBindingsQueryService service = new(inventory.Object);

        AzureAiWorkloadIdentityBindingsResponse? response =
            await service.TryListForSnapshotAsync(scope, snapshotId, CancellationToken.None);

        response.Should().BeNull();
    }

    [Fact]
    public async Task TryListForSnapshotAsync_uses_materialized_rows_without_loading_snapshot_detail()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid snapshotId = Guid.NewGuid();

        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        inventory
            .Setup(repository => repository.ListMaterializedAiWorkloadIdentityBindingsAsync(
                scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureAiWorkloadIdentityBindingRecord
                {
                    WorkloadAzureResourceId = CognitiveArm,
                    AiWorkloadKind = AzureAiWorkloadKindWireNames.CognitiveServicesAccount,
                    HasIdentityBinding = true,
                    IdentityAzureResourceId = ManagedIdentityArm,
                    IdentityBindingProvenance = nameof(ProvenanceKind.ObservedFact),
                },
            ]);

        AzureAiWorkloadIdentityBindingsQueryService service = new(inventory.Object);

        AzureAiWorkloadIdentityBindingsResponse? response =
            await service.TryListForSnapshotAsync(scope, snapshotId, CancellationToken.None);

        response.Should().NotBeNull();
        response!.Items.Should().ContainSingle();
        inventory.Verify(
            repository => repository.TryGetSnapshotDetailAsync(
                scope,
                snapshotId,
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryListForSnapshotAsync_maps_entra_groups_from_materialized_rows()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid snapshotId = Guid.NewGuid();
        const string groupNode = "azure-ad://principal/bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        inventory
            .Setup(repository => repository.ListMaterializedAiWorkloadIdentityBindingsAsync(
                scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureAiWorkloadIdentityBindingRecord
                {
                    WorkloadAzureResourceId = CognitiveArm,
                    AiWorkloadKind = AzureAiWorkloadKindWireNames.CognitiveServicesAccount,
                    HasIdentityBinding = true,
                    IdentityAzureResourceId = ManagedIdentityArm,
                    EntraDirectGroupNodeIds = [groupNode],
                },
            ]);

        AzureAiWorkloadIdentityBindingsQueryService service = new(inventory.Object);

        AzureAiWorkloadIdentityBindingsResponse? response =
            await service.TryListForSnapshotAsync(scope, snapshotId, CancellationToken.None);

        response.Should().NotBeNull();
        response!.Items.Single().EntraDirectGroupNodeIds.Should().ContainSingle().Which.Should().Be(groupNode);
    }
}