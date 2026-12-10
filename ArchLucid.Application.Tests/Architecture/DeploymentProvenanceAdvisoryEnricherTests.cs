using ArchLucid.Application.Architecture;
using ArchLucid.ContextIngestion.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentProvenanceAdvisoryEnricherTests
{
    [Fact]
    public async Task EnrichAsync_uses_explicit_inventory_snapshot_and_rewrites_graph_metadata()
    {
        Guid inventorySnapshotId = Guid.NewGuid();
        const string armId =
            "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/internal";

        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:1",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = armId,
                    Name = "internal",
                },
            ],
        };

        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "p",
            CreatedUtc = DateTime.UtcNow,
        };

        snapshot.SourceHashes[ContextScopeMetadataKeys.DeploymentProvenanceGraphs] =
            DeploymentProvenanceGraphSnapshotCodec.Serialize([graph]);

        Mock<IAdvisoryTerraformRepresentationRepository> advisory = new(MockBehavior.Strict);
        advisory
            .Setup(r => r.ListMappingsBySnapshotIdAsync(
                It.IsAny<ScopeContext>(),
                inventorySnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new AdvisoryTerraformResourceMappingRecord
                {
                    MappingId = Guid.NewGuid(),
                    SnapshotId = inventorySnapshotId,
                    AzureResourceId = armId,
                    TerraformAddress = "module.network.azurerm_subnet.internal",
                    GenerationMethod = AdvisoryTerraformGenerationMethod.AztfexportPrimary,
                },
            ]);

        Mock<IAzureInventorySnapshotRepository> inventory = new(MockBehavior.Strict);
        inventory
            .Setup(r => r.TryGetSnapshotDetailAsync(
                It.IsAny<ScopeContext>(),
                inventorySnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AzureInventorySnapshotDetailReadModel?)null);

        DeploymentProvenanceAdvisoryEnricher sut = new(
            Mock.Of<IArchitectureInventoryBindingRepository>(MockBehavior.Strict),
            advisory.Object,
            inventory.Object);

        ContextIngestionRequest request = new()
        {
            RunId = snapshot.RunId,
            ProjectId = "p",
            AdvisoryTerraformInventorySnapshotId = inventorySnapshotId,
        };

        await sut.EnrichAsync(
            snapshot,
            request,
            new RunRecord { RunId = snapshot.RunId, ProjectId = "p", CreatedUtc = DateTime.UtcNow },
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            CancellationToken.None);

        snapshot.SourceHashes[ContextScopeMetadataKeys.AdvisoryTerraformInventorySnapshotId]
            .Should()
            .Be(inventorySnapshotId.ToString("D"));
        DeploymentProvenanceGraphSnapshotCodec.ReadFromSnapshot(snapshot)
            .Should()
            .ContainSingle(g => g.Edges.Count > 0);
    }

    [Fact]
    public async Task EnrichAsync_resolves_snapshot_from_architecture_inventory_binding_when_request_omits_id()
    {
        Guid architectureId = Guid.NewGuid();
        Guid boundSnapshotId = Guid.NewGuid();

        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-2",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "module:root",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance,
                    ReferenceId = "root",
                    Name = "root",
                },
            ],
        };

        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "p2",
            CreatedUtc = DateTime.UtcNow,
        };
        snapshot.SourceHashes[ContextScopeMetadataKeys.DeploymentProvenanceGraphs] =
            DeploymentProvenanceGraphSnapshotCodec.Serialize([graph]);

        Mock<IArchitectureInventoryBindingRepository> bindingRepo = new(MockBehavior.Strict);
        bindingRepo
            .Setup(r => r.TryGetByArchitectureIdAsync(
                It.IsAny<ScopeContext>(),
                architectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureInventoryBindingRecord
            {
                ArchitectureId = architectureId,
                TenantId = Guid.NewGuid(),
                WorkspaceId = Guid.NewGuid(),
                ScopeProjectId = Guid.NewGuid(),
                SnapshotId = boundSnapshotId,
                BoundBy = "test",
                BoundUtc = DateTime.UtcNow,
            });

        Mock<IAdvisoryTerraformRepresentationRepository> advisory = new(MockBehavior.Strict);
        advisory
            .Setup(r => r.ListMappingsBySnapshotIdAsync(
                It.IsAny<ScopeContext>(),
                boundSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IAzureInventorySnapshotRepository> inventory = new(MockBehavior.Strict);
        inventory
            .Setup(r => r.TryGetSnapshotDetailAsync(
                It.IsAny<ScopeContext>(),
                boundSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AzureInventorySnapshotDetailReadModel?)null);

        DeploymentProvenanceAdvisoryEnricher sut = new(bindingRepo.Object, advisory.Object, inventory.Object);

        await sut.EnrichAsync(
            snapshot,
            new ContextIngestionRequest { RunId = snapshot.RunId, ProjectId = "p2" },
            new RunRecord
            {
                RunId = snapshot.RunId,
                ProjectId = "p2",
                ArchitectureId = architectureId,
                CreatedUtc = DateTime.UtcNow,
            },
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            CancellationToken.None);

        snapshot.SourceHashes[ContextScopeMetadataKeys.AdvisoryTerraformInventorySnapshotId]
            .Should()
            .Be(boundSnapshotId.ToString("D"));
    }
}