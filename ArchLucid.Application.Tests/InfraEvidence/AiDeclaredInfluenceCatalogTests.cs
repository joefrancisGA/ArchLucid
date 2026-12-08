using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AiDeclaredInfluenceCatalogTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    [Fact]
    public void ListActive_returns_binding_for_current_assertion_on_ai_workload()
    {
        Guid workloadCloudId = Guid.NewGuid();
        DateTime utcNow = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid(), TenantId = Guid.NewGuid() },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = workloadCloudId,
                },
            ],
        };

        List<SecurityAssetAssertionRecord> assertions =
        [
            new()
            {
                AssertionId = Guid.NewGuid(),
                CloudResourceId = workloadCloudId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(30),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("public-web-corpus"),
            },
        ];

        IReadOnlyList<AiDeclaredInfluenceBinding> active =
            AiDeclaredInfluenceCatalog.ListActive(snapshot, assertions, utcNow);

        active.Should().ContainSingle()
            .Which.SourceLabel.Should().Be("public-web-corpus");
    }

    [Fact]
    public void ListActive_skips_expired_assertion_and_non_ai_cloud_resource()
    {
        Guid workloadCloudId = Guid.NewGuid();
        Guid storageCloudId = Guid.NewGuid();
        DateTime utcNow = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid(), TenantId = Guid.NewGuid() },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = workloadCloudId,
                },
            ],
        };

        List<SecurityAssetAssertionRecord> assertions =
        [
            new()
            {
                AssertionId = Guid.NewGuid(),
                CloudResourceId = workloadCloudId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(-1),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("expired"),
            },
            new()
            {
                AssertionId = Guid.NewGuid(),
                CloudResourceId = storageCloudId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(30),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("wrong-resource"),
            },
        ];

        AiDeclaredInfluenceCatalog.ListActive(snapshot, assertions, utcNow).Should().BeEmpty();
    }
}