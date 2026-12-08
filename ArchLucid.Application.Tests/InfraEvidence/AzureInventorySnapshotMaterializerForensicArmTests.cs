using System.IO.Compression;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class AzureInventorySnapshotMaterializerForensicArmTests
{
    [Fact]
    public async Task TryMaterializePackageAsync_reports_forensic_counts_after_blob_hydration()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid snapshotId = Guid.NewGuid();
        const string armId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string document = """{"properties":{"provisioningState":"Succeeded"}}""";

        InMemoryArtifactBlobStore blobStore = new();
        string blobUri = await blobStore.WriteAsync(
            AzureExtractorForensicArmDocumentBlobKeys.ContainerName,
            "test/doc.json",
            document,
            CancellationToken.None);

        byte[] zipBytes = BuildZipWithForensicBlobPointer(armId, blobUri);

        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        snapshotRepository
            .Setup(r => r.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SubscriptionId = "sub",
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
            });

        snapshotRepository
            .Setup(r => r.MaterializeSnapshotAsync(
                scope,
                snapshotId,
                It.IsAny<AzureInventorySnapshotMaterializeWriteRequest>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<ICloudResourceIdentityDirectory> identityDirectory = new();
        identityDirectory
            .Setup(d => d.UpsertSnapshotBatchAsync(
                scope,
                CloudProvider.Azure,
                snapshotId,
                It.IsAny<IReadOnlyList<CloudResourceIdentitySnapshotWrite>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, CloudResourceIdentityRecord>(StringComparer.OrdinalIgnoreCase));

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> coordinator = new();
        coordinator
            .Setup(c => c.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer sut = new(
            snapshotRepository.Object,
            identityDirectory.Object,
            coordinator.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance,
            blobStore);

        AzureInventorySnapshotMaterializeResult result = await sut.TryMaterializePackageAsync(
            scope,
            snapshotId,
            Guid.NewGuid(),
            zipBytes,
            AzureInventoryCaptureMethod.HostedReader,
            "hosted-1.0.0",
            CancellationToken.None);

        result.Succeeded.Should().BeTrue(result.ErrorMessage);
        result.ForensicArmResourceDocumentCount.Should().Be(1);
        result.ForensicArmResourceDocumentHydratedCount.Should().Be(1);
    }

    [Fact]
    public async Task TryMaterializePackageAsync_merges_auto_flattened_properties_from_hydrated_forensic_json()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid snapshotId = Guid.NewGuid();
        const string armId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string document = """
            {"properties":{"provisioningState":"Succeeded","minimumTlsVersion":"TLS1_2"}}
            """;

        InMemoryArtifactBlobStore blobStore = new();
        string blobUri = await blobStore.WriteAsync(
            AzureExtractorForensicArmDocumentBlobKeys.ContainerName,
            "test/doc.json",
            document,
            CancellationToken.None);

        byte[] zipBytes = BuildZipWithForensicBlobPointer(armId, blobUri, includeResourceRow: true);
        AzureInventorySnapshotMaterializeWriteRequest? captured = null;

        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        snapshotRepository
            .Setup(r => r.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SubscriptionId = "sub",
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
            });

        snapshotRepository
            .Setup(r => r.MaterializeSnapshotAsync(
                scope,
                snapshotId,
                It.IsAny<AzureInventorySnapshotMaterializeWriteRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ScopeContext, Guid, AzureInventorySnapshotMaterializeWriteRequest, CancellationToken>(
                (_, _, request, _) => captured = request)
            .Returns(Task.CompletedTask);

        Mock<ICloudResourceIdentityDirectory> identityDirectory = new();
        identityDirectory
            .Setup(d => d.UpsertSnapshotBatchAsync(
                scope,
                CloudProvider.Azure,
                snapshotId,
                It.IsAny<IReadOnlyList<CloudResourceIdentitySnapshotWrite>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScopeContext _, CloudProvider _, Guid _,
                    IReadOnlyList<CloudResourceIdentitySnapshotWrite> rows, CancellationToken _) =>
                (IReadOnlyDictionary<string, CloudResourceIdentityRecord>)rows
                    .DistinctBy(row => row.ExternalResourceId, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        row => ArmResourceIdNormalizer.Normalize(row.ExternalResourceId),
                        row => new CloudResourceIdentityRecord
                        {
                            CloudResourceId = Guid.NewGuid(),
                            ExternalResourceIdNormalized = ArmResourceIdNormalizer.Normalize(row.ExternalResourceId),
                            Provider = CloudProvider.Azure,
                        },
                        StringComparer.OrdinalIgnoreCase));

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> coordinator = new();
        coordinator
            .Setup(c => c.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer sut = new(
            snapshotRepository.Object,
            identityDirectory.Object,
            coordinator.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance,
            blobStore);

        AzureInventorySnapshotMaterializeResult result = await sut.TryMaterializePackageAsync(
            scope,
            snapshotId,
            Guid.NewGuid(),
            zipBytes,
            AzureInventoryCaptureMethod.HostedReader,
            "hosted-1.0.0",
            CancellationToken.None);

        result.Succeeded.Should().BeTrue(result.ErrorMessage);
        captured.Should().NotBeNull();
        captured!.Properties.Should().Contain(property =>
            property.PropertyKey == "minimumTlsVersion"
            && property.PropertyValue == "TLS1_2");
    }

    private static byte[] BuildZipWithForensicBlobPointer(
        string armId,
        string artifactBlobUri,
        bool includeResourceRow = false)
    {
        JsonSerializerOptions options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        object[] forensicRows =
        [
            new
            {
                resourceId = armId,
                resourceType = "Microsoft.Storage/storageAccounts",
                captureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet,
                status = AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob,
                apiVersion = "2021-04-01",
                document = (string?)null,
                packageSpillEntry = (string?)null,
                artifactBlobUri,
                warningCode = (string?)null,
            },
        ];

        using MemoryStream output = new();

        using (ZipArchive archive = new(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(
                archive,
                AzureExtractorPackageZipEntryNames.Manifest,
                """
                {
                  "schemaVersion": 2,
                  "scriptVersion": "hosted-1.0.0",
                  "collectionTimestamp": "2026-01-01T00:00:00Z",
                  "subscriptionId": "sub",
                  "scope": "/subscriptions/sub",
                  "warnings": []
                }
                """);
            string resourcesJson = includeResourceRow
                ? $$"""
                  [
                    {
                      "resourceId": "{{armId}}",
                      "resourceType": "Microsoft.Storage/storageAccounts",
                      "name": "sa1",
                      "location": "eastus",
                      "properties": {
                        "provisioningState": "Succeeded"
                      }
                    }
                  ]
                  """
                : "[]";
            WriteEntry(archive, AzureExtractorPackageZipEntryNames.Resources, resourcesJson);
            WriteEntry(
                archive,
                AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments,
                JsonSerializer.Serialize(forensicRows, options));
        }

        return output.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string entryName, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }
}