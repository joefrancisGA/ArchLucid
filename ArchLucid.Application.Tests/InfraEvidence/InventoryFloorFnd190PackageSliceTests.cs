using System.IO.Compression;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Interfaces;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Integrations.AzureExtractor;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
///     Package-slice integration for inventory FND-190: hosted extractor ZIP companions through inventory read,
///     security-edge materialize, graph resolve, and data-flow compile with floor gap captions.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryFloorFnd190PackageSliceTests
{
    [Fact]
    public void Package_slice_adf_companions_materialize_to_graph_and_emit_data_flow_floor_gap_captions()
    {
        const string factoryId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        byte[] zipBytes = BuildAdfFloorManualPackageZip(factoryId, storageId);

        RunAdfFloorPackageThroughDataFlowOracle(zipBytes, factoryId, storageId);
    }

    [Fact]
    public void Hosted_golden_zip_adf_companions_match_collector_layout_and_data_flow_floor_gaps()
    {
        const string factoryId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        BuildAdfFloorCompanionRows(
            factoryId,
            storageId,
            out IReadOnlyList<AzureInventoryAdfLinkedServiceRow> linkedServices,
            out IReadOnlyList<AzureInventoryAdfDatasetRow> datasets,
            out IReadOnlyList<AzureInventoryAdfPipelineFlowRow> pipelineFlows);

        IReadOnlyList<HostedAzureArmResourceRecord> resources =
        [
            new HostedAzureArmResourceRecord(
                ResourceType: "Microsoft.DataFactory/factories",
                ResourceId: factoryId,
                Name: "adf1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>()),
            new HostedAzureArmResourceRecord(
                ResourceType: "Microsoft.Storage/storageAccounts",
                ResourceId: storageId,
                Name: "sa1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>()),
        ];

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "sub",
            resources,
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-12-08T18:00:00Z"),
            adfLinkedServices: linkedServices.ToList(),
            adfDatasets: datasets.ToList(),
            adfPipelineFlows: pipelineFlows.ToList());

        using MemoryStream verifyStream = new(zipBytes);

        using (ZipArchive archive = new(verifyStream, ZipArchiveMode.Read, leaveOpen: true))
        {
            archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Should().NotBeNull();
            archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfLinkedServices)!.Should().NotBeNull();
            archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfPipelineFlows)!.Should().NotBeNull();
        }

        RunAdfFloorPackageThroughDataFlowOracle(zipBytes, factoryId, storageId);
    }

    [Fact]
    public void Hosted_golden_zip_pe_storage_network_companions_materialize_private_endpoint_target()
    {
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string peId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default";

        IReadOnlyList<HostedAzureArmResourceRecord> resources =
        [
            new HostedAzureArmResourceRecord(
                ResourceType: "Microsoft.Storage/storageAccounts",
                ResourceId: storageId,
                Name: "sa1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>()),
            new HostedAzureArmResourceRecord(
                ResourceType: "Microsoft.Network/privateEndpoints",
                ResourceId: peId,
                Name: "pe1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["subnet.id"] = subnetId,
                    ["privateLinkServiceId[0]"] = storageId,
                }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> networkAssociations =
        [
            new HostedAzureArmNetworkAssociationRecord(
                peId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.PeToSubnet),
            new HostedAzureArmNetworkAssociationRecord(
                peId,
                storageId,
                AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget),
        ];

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "sub",
            resources,
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-12-08T21:00:00Z"),
            networkAssociations: networkAssociations.ToList());

        using MemoryStream verifyStream = new(zipBytes);

        using (ZipArchive archive = new(verifyStream, ZipArchiveMode.Read, leaveOpen: true))
        {
            archive.GetEntry(AzureExtractorPackageZipEntryNames.NetworkAssociations)!.Should().NotBeNull();
            archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Should().NotBeNull();
        }

        using MemoryStream zipStream = new(zipBytes);

        AzureExtractorPackageInventoryReadResult inventory =
            AzureExtractorPackageInventoryReader.TryReadFromZip(zipStream);

        inventory.Succeeded.Should().BeTrue(inventory.Error ?? "package inventory read should succeed");
        inventory.NetworkAssociations.Should().NotBeEmpty();

        AzureInventorySecurityEdgeMaterializeResult securityEdges = MaterializeInventorySecurityEdges(inventory);

        string expectedToId = ArmResourceIdNormalizer.Normalize(storageId);
        string expectedFromId = ArmResourceIdNormalizer.Normalize(peId);

        securityEdges.Relationships.Should().Contain(relationship =>
            relationship.InferenceSource == GraphEdgeInferenceSources.InventoryPrivateEndpoint
            && relationship.FromAzureResourceId == expectedFromId
            && relationship.ToAzureResourceId == expectedToId);

        IReadOnlyList<AzureInventoryDataFlowFloorGap> storeHopGaps = AzureInventoryDataFlowFloorOracle.FindGaps(
            resources: [],
            relationships:
            [
                new AzureInventoryDataFlowFloorRelationship
                {
                    FromResourceId = peId,
                    ToResourceId = storageId,
                    AssociationType = AzureInventoryRelationshipAssociationTypes.PeReachableTarget,
                    FromArmType = "Microsoft.Network/privateEndpoints",
                    ToArmType = "Microsoft.Storage/storageAccounts",
                },
            ],
            canvasNodeIds: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            paintedEdgeKeys: new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        storeHopGaps.Should().ContainSingle(gap =>
            gap.Kind == AzureInventoryDataFlowFloorGapKind.StoreReachHop);
    }

    private static AzureInventorySecurityEdgeMaterializeResult MaterializeInventorySecurityEdges(
        AzureExtractorPackageInventoryReadResult inventory)
    {
        return AzureInventorySecurityEdgeMaterializer.Materialize(
            inventory.Resources,
            inventory.RoleAssignments,
            inventory.NetworkAssociations,
            inventory.PolicyAssignments,
            inventory.DiagnosticSettings,
            inventory.FederatedCredentials,
            inventory.FederatedCredentialsFilePresent,
            inventory.EntraGroupMemberships,
            inventory.EntraGroupMembershipsFilePresent,
            inventory.EffectiveNetworkControls,
            inventory.EffectiveNetworkControlsFilePresent,
            inventory.AdfLinkedServices,
            inventory.AdfLinkedServicesFilePresent,
            inventory.AdfDatasets,
            inventory.AdfDatasetsFilePresent,
            inventory.AdfPipelineFlows,
            inventory.AdfPipelineFlowsFilePresent,
            inventory.AdfTriggers,
            inventory.AdfTriggersFilePresent,
            inventory.AdfIntegrationRuntimes,
            inventory.AdfIntegrationRuntimesFilePresent,
            inventory.AdfDataflows,
            inventory.AdfDataflowsFilePresent,
            inventory.EventGridSubscriptions,
            inventory.EventGridSubscriptionsFilePresent,
            inventory.LogicAppConnections,
            inventory.LogicAppConnectionsFilePresent,
            inventory.MessagingAssociations,
            inventory.MessagingAssociationsFilePresent,
            inventory.PaasChildAssociations,
            inventory.PaasChildAssociationsFilePresent,
            inventory.ServiceConnectorLinks,
            inventory.ServiceConnectorLinksFilePresent,
            inventory.AppSettingHosts,
            inventory.AppSettingHostsFilePresent,
            inventory.DependencyObservations,
            inventory.DependencyObservationsFilePresent,
            inventory.SqlDatabasePrincipals,
            inventory.SqlDatabasePrincipalsFilePresent,
            inventory.RecoveryServicesProtectedItems,
            inventory.RecoveryServicesProtectedItemsFilePresent,
            inventory.ApplicationOwners,
            inventory.ApplicationOwnersFilePresent,
            inventory.DirectoryRoleAssignments,
            inventory.DirectoryRoleAssignmentsFilePresent,
            inventory.EntraApplicationRegistrations,
            inventory.GraphAppRoleAssignments,
            inventory.GraphAppRoleAssignmentsFilePresent);
    }

    private static void RunAdfFloorPackageThroughDataFlowOracle(
        byte[] zipBytes,
        string factoryId,
        string storageId)
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid snapshotId = Guid.NewGuid();

        using MemoryStream zipStream = new(zipBytes);

        AzureExtractorPackageInventoryReadResult inventory =
            AzureExtractorPackageInventoryReader.TryReadFromZip(zipStream);

        inventory.Succeeded.Should().BeTrue(inventory.Error ?? "package inventory read should succeed");
        inventory.AdfLinkedServicesFilePresent.Should().BeTrue();
        inventory.AdfPipelineFlowsFilePresent.Should().BeTrue();

        AzureInventorySecurityEdgeMaterializeResult securityEdges = MaterializeInventorySecurityEdges(inventory);

        securityEdges.AdfExternalSources.Should().NotBeEmpty();
        securityEdges.Relationships.Should().Contain(relationship =>
            relationship.RelationshipType == AzureInventoryRelationshipAssociationTypes.AdfWritesTo);
        securityEdges.Relationships.Should().Contain(relationship =>
            relationship.RelationshipType == AzureInventoryRelationshipAssociationTypes.AdfReadsFrom);

        AzureInventorySnapshotDetailReadModel snapshotDetail = BuildSnapshotDetail(
            scope,
            snapshotId,
            inventory,
            securityEdges);

        AzureInventorySnapshotGraphResolver graphResolver = new(Mock.Of<IAzureInventorySnapshotRepository>());
        AzureInventorySnapshotGraphResolveResult graphResult =
            graphResolver.ResolveGraphFromSnapshot(snapshotDetail);

        graphResult.Succeeded.Should().BeTrue(graphResult.ErrorMessage ?? "graph resolve should succeed");
        graphResult.Graph.Should().NotBeNull();

        graphResult.Graph!.Edges.Should().Contain(edge =>
            string.Equals(edge.EdgeType, AzureInventoryRelationshipAssociationTypes.AdfWritesTo, StringComparison.OrdinalIgnoreCase));

        IDiagramAstFromGraphCompiler compiler = new DiagramAstFromGraphCompiler();
        compiler.Compile(graphResult.Graph, DiagramMode.DataFlow);

        string externalNodeKey =
            AzureInventoryAdfExternalSourceNodeFactory.BuildNodeKey(factoryId, "SqlLS");

        List<AzureInventoryDataFlowFloorResource> floorResources = securityEdges.AdfExternalSources
            .Select(source => new AzureInventoryDataFlowFloorResource
            {
                ResourceId = source.ExternalNodeKey,
                IsExternalSource = true,
            })
            .ToList();

        List<AzureInventoryDataFlowFloorRelationship> floorRelationships = securityEdges.Relationships
            .Where(relationship =>
                AzureInventoryDataFlowEvidenceCatalog.IncludeOnDataFlow(
                    relationship.RelationshipType,
                    relationship.InferenceSource))
            .Select(relationship => new AzureInventoryDataFlowFloorRelationship
            {
                FromResourceId = relationship.FromAzureResourceId,
                ToResourceId = relationship.ToAzureResourceId,
                AssociationType = relationship.RelationshipType,
                InferenceSource = relationship.InferenceSource,
            })
            .ToList();

        HashSet<string> partialCanvas = new(StringComparer.OrdinalIgnoreCase)
        {
            ArmResourceIdNormalizer.Normalize(factoryId),
            ArmResourceIdNormalizer.Normalize(storageId),
        };

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps = AzureInventoryDataFlowFloorOracle.FindGaps(
            floorResources,
            floorRelationships,
            partialCanvas,
            paintedEdgeKeys: new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        gaps.Should().Contain(
            gap =>
                gap.Kind == AzureInventoryDataFlowFloorGapKind.SourceCard
                && gap.SubjectId == externalNodeKey,
            "ZIP companions should emit external sources the floor oracle treats as required source cards");
        gaps.Should().Contain(
            gap => gap.Kind == AzureInventoryDataFlowFloorGapKind.MovementEdge,
            "ZIP pipeline flows should emit movement edges the floor oracle tracks");
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshotDetail(
        ScopeContext scope,
        Guid snapshotId,
        AzureExtractorPackageInventoryReadResult inventory,
        AzureInventorySecurityEdgeMaterializeResult securityEdges)
    {
        List<AzureInventoryResourceRecord> resources = [];
        Dictionary<string, Guid> cloudIdsByArmId = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureExtractorExtendedResourceRow row in inventory.Resources)
        {
            string normalizedArmId = ArmResourceIdNormalizer.Normalize(row.AzureResourceId);
            Guid cloudResourceId = Guid.NewGuid();
            cloudIdsByArmId[normalizedArmId] = cloudResourceId;

            resources.Add(new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(),
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                CloudResourceId = cloudResourceId,
                AzureResourceId = normalizedArmId,
                ResourceType = row.ResourceType,
                ResourceGroup = row.ResourceGroup,
                SubscriptionId = "sub",
            });
        }

        List<AzureInventoryResourceRelationshipReadModel> relationships = securityEdges.Relationships
            .Select(relationship => new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = relationship.FromAzureResourceId,
                ToAzureResourceId = relationship.ToAzureResourceId,
                RelationshipType = relationship.RelationshipType,
                InferenceSource = relationship.InferenceSource,
                ProvenanceKind = relationship.ProvenanceKind,
            })
            .ToList();

        List<AzureInventoryAdfExternalSourceReadModel> externalSources = securityEdges.AdfExternalSources
            .Select(source => new AzureInventoryAdfExternalSourceReadModel
            {
                ExternalNodeKey = source.ExternalNodeKey,
                LinkedServiceName = source.LinkedServiceName,
                LinkedServiceType = source.LinkedServiceType,
                TargetHost = source.TargetHost,
                FactoryResourceId = source.FactoryResourceId,
                IntegrationRuntimeName = source.IntegrationRuntimeName,
                HostInKeyVault = source.HostInKeyVault,
                KeyVaultResourceId = source.KeyVaultResourceId,
            })
            .ToList();

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                SubscriptionId = "sub",
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            },
            Resources = resources,
            Relationships = relationships,
            AdfExternalSources = externalSources,
        };
    }

    private static byte[] BuildAdfFloorManualPackageZip(string factoryId, string storageId)
    {
        string resourcesJson = $$"""
            [
              {
                "resourceId": "{{factoryId}}",
                "resourceType": "Microsoft.DataFactory/factories",
                "name": "adf1",
                "location": "eastus",
                "properties": {}
              },
              {
                "resourceId": "{{storageId}}",
                "resourceType": "Microsoft.Storage/storageAccounts",
                "name": "sa1",
                "location": "eastus",
                "properties": {}
              }
            ]
            """;

        BuildAdfFloorCompanionRows(
            factoryId,
            storageId,
            out IReadOnlyList<AzureInventoryAdfLinkedServiceRow> linkedServices,
            out IReadOnlyList<AzureInventoryAdfDatasetRow> datasets,
            out IReadOnlyList<AzureInventoryAdfPipelineFlowRow> pipelineFlows);

        JsonSerializerOptions jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        string linkedServicesJson = JsonSerializer.Serialize(linkedServices, jsonOptions);
        string datasetsJson = JsonSerializer.Serialize(datasets, jsonOptions);
        string pipelineFlowsJson = JsonSerializer.Serialize(pipelineFlows, jsonOptions);

        using MemoryStream stream = new();

        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.Resources, resourcesJson);
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.RoleAssignments, "[]");
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.NetworkAssociations, "[]");
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.PolicyAssignments, "[]");
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.DiagnosticSettings, "[]");
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.EntraGroupMemberships, "[]");
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.AdfLinkedServices, linkedServicesJson);
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.AdfDatasets, datasetsJson);
            WriteZipEntry(archive, AzureExtractorPackageZipEntryNames.AdfPipelineFlows, pipelineFlowsJson);
        }

        return stream.ToArray();
    }

    private static void BuildAdfFloorCompanionRows(
        string factoryId,
        string storageId,
        out IReadOnlyList<AzureInventoryAdfLinkedServiceRow> linkedServices,
        out IReadOnlyList<AzureInventoryAdfDatasetRow> datasets,
        out IReadOnlyList<AzureInventoryAdfPipelineFlowRow> pipelineFlows)
    {
        linkedServices =
        [
            new AzureInventoryAdfLinkedServiceRow
            {
                FactoryResourceId = factoryId,
                LinkedServiceResourceId = $"{factoryId}/linkedservices/SqlLS",
                LinkedServiceName = "SqlLS",
                LinkedServiceType = "SqlServer",
                TargetHost = "sql.partner.example",
                CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.TargetUnresolved,
            },
            new AzureInventoryAdfLinkedServiceRow
            {
                FactoryResourceId = factoryId,
                LinkedServiceResourceId = $"{factoryId}/linkedservices/BlobLS",
                LinkedServiceName = "BlobLS",
                LinkedServiceType = "AzureBlobStorage",
                TargetResourceId = storageId,
                CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
            },
        ];

        datasets =
        [
            new AzureInventoryAdfDatasetRow
            {
                FactoryResourceId = factoryId,
                DatasetResourceId = $"{factoryId}/datasets/SourceDs",
                DatasetName = "SourceDs",
                LinkedServiceName = "SqlLS",
            },
            new AzureInventoryAdfDatasetRow
            {
                FactoryResourceId = factoryId,
                DatasetResourceId = $"{factoryId}/datasets/SinkDs",
                DatasetName = "SinkDs",
                LinkedServiceName = "BlobLS",
            },
        ];

        pipelineFlows =
        [
            new AzureInventoryAdfPipelineFlowRow
            {
                FactoryResourceId = factoryId,
                PipelineResourceId = $"{factoryId}/pipelines/p1",
                PipelineName = "p1",
                ActivityName = "CopySqlToBlob",
                ActivityType = "Copy",
                FlowDirection = AzureInventoryAdfPipelineFlowDirection.Read,
                DatasetName = "SourceDs",
            },
            new AzureInventoryAdfPipelineFlowRow
            {
                FactoryResourceId = factoryId,
                PipelineResourceId = $"{factoryId}/pipelines/p1",
                PipelineName = "p1",
                ActivityName = "CopySqlToBlob",
                ActivityType = "Copy",
                FlowDirection = AzureInventoryAdfPipelineFlowDirection.Write,
                DatasetName = "SinkDs",
            },
        ];
    }

    private static void WriteZipEntry(ZipArchive archive, string entryName, string contents)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName);
        using StreamWriter writer = new(entry.Open(), Encoding.UTF8);
        writer.Write(contents);
    }
}