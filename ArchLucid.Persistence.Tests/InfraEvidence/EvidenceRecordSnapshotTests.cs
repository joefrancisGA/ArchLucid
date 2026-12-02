using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class EvidenceRecordSnapshotTests
{
    [Fact]
    public void Audit_header_keeps_its_collected_metadata_when_source_lists_change()
    {
        Guid inventorySnapshotId = Guid.NewGuid();
        List<string> subscriptions = ["subscription-one"];
        List<string> failures = ["collector unavailable"];
        List<string> warnings = ["partial inventory"];
        List<Guid> inventory = [inventorySnapshotId];
        AuditEvidenceSnapshotHeaderRecord header = new()
        {
            SubscriptionIds = subscriptions,
            Failures = failures,
            Warnings = warnings,
            InventorySnapshotIds = inventory,
        };

        subscriptions.Clear();
        failures.Add("later collection failure");
        warnings.Clear();
        inventory.Clear();

        Assert.Equal("subscription-one", Assert.Single(header.SubscriptionIds));
        Assert.Equal("collector unavailable", Assert.Single(header.Failures));
        Assert.Equal("partial inventory", Assert.Single(header.Warnings));
        Assert.Equal(inventorySnapshotId, Assert.Single(header.InventorySnapshotIds));
    }

    [Fact]
    public void Audit_header_digest_is_detached_and_its_json_shape_is_unchanged()
    {
        byte[] expected = SHA256.HashData("sample audit snapshot"u8);
        byte[] original = expected.ToArray();
        AuditEvidenceSnapshotHeaderRecord header = new()
        {
            EvidenceHashSha256 = original,
            Warnings = ["sample collection warning"],
        };

        original[0] ^= 1;
        byte[] returned = header.EvidenceHashSha256;
        returned[1] ^= 1;
        string json = JsonSerializer.Serialize(header);

        Assert.Equal(expected, header.EvidenceHashSha256);
        using JsonDocument document = JsonDocument.Parse(json);
        Assert.Equal(Convert.ToBase64String(expected), document.RootElement.GetProperty("EvidenceHashSha256").GetString());
        AuditEvidenceSnapshotHeaderRecord? decoded = JsonSerializer.Deserialize<AuditEvidenceSnapshotHeaderRecord>(json);
        Assert.NotNull(decoded);
        Assert.Equal(expected, decoded.EvidenceHashSha256);
        Assert.Equal("sample collection warning", Assert.Single(decoded.Warnings));
    }

    [Fact]
    public async Task Stored_brand_checksum_survives_buffer_reuse_and_a_status_update()
    {
        InMemoryBrandAssetRepository repository = new();
        Guid tenant = Guid.NewGuid();
        Guid asset = Guid.NewGuid();
        byte[] expected = SHA256.HashData("sample brand image"u8);
        byte[] original = expected.ToArray();
        BrandAssetRecord record = new()
        {
            TenantId = tenant,
            AssetId = asset,
            AssetType = BrandAssetType.LogoPrimary,
            ChecksumSha256 = original,
            Status = BrandAssetStatus.Staged,
        };

        await repository.InsertAsync(record, CancellationToken.None);
        original[0] ^= 1;
        BrandAssetRecord? read = await repository.TryGetByIdAsync(tenant, asset, CancellationToken.None);
        Assert.NotNull(read);
        byte[] returned = read.ChecksumSha256;
        returned[1] ^= 1;

        await repository.UpdateStatusAsync(
            tenant, asset, BrandAssetStatus.Active, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            CancellationToken.None);
        BrandAssetRecord? updated = await repository.TryGetByIdAsync(tenant, asset, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.Equal(BrandAssetStatus.Active, updated.Status);
        Assert.Equal(expected, updated.ChecksumSha256);
    }
}
