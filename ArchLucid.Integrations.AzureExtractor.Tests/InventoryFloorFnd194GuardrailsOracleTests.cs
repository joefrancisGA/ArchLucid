using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd194GuardrailsOracleTests
{
    [Fact]
    public void Package_byte_size_oracle_matches_guardrail_constant_and_warning_code()
    {
        string json =
            InventoryFloorAssuranceFixtureReader.ReadText(
                "inventory-floor",
                "fnd194-package-byte-size-oracle-case.json");

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        root.GetProperty("largePackageWarningBytes").GetInt32()
            .Should()
            .Be(HostedAzureExtractorPackageSizeGuardrails.LargePackageWarningBytes);

        string warningCode = root.GetProperty("warningCode").GetString()!;

        warningCode.Should().Be(AzureInventoryComprehensiveCollectionWarningCodes.PackageByteSizeLarge);
    }

    [Fact]
    public void Forensic_get_budget_oracle_matches_core_policy_constants()
    {
        string json =
            InventoryFloorAssuranceFixtureReader.ReadText(
                "inventory-floor",
                "fnd194-forensic-get-budget-oracle-case.json");

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        root.GetProperty("maxReaderGetAttemptsPerCollection").GetInt32()
            .Should()
            .Be(HostedAzureForensicArmReaderGetBudgetPolicy.MaxReaderGetAttemptsPerCollection);

        root.GetProperty("maxReaderGetAttemptsPerSubscription").GetInt32()
            .Should()
            .Be(HostedAzureForensicArmReaderGetBudgetPolicy.MaxReaderGetAttemptsPerSubscription);
    }

    [Fact]
    public void Golden_forensic_zip_round_trips_minimal_hosted_package()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        AzureInventoryForensicArmResourceDocumentRow forensicRow = new()
        {
            ResourceId = armId,
            ResourceType = "Microsoft.Storage/storageAccounts",
            CaptureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.List,
            Status = AzureInventoryForensicArmResourceDocumentStatuses.Succeeded,
            DocumentJson = """{"properties":{"minimumTlsVersion":"TLS1_2"}}""",
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [
                new HostedAzureArmResourceRecord(
                    ResourceType: "Microsoft.Storage/storageAccounts",
                    ResourceId: armId,
                    Name: "sa1",
                    Location: "eastus",
                    Sku: null,
                    Tags: null,
                    Properties: new Dictionary<string, object?>()),
            ],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-12-08T20:00:00Z"),
            forensicArmResourceDocuments: [forensicRow]);

        using MemoryStream verifyStream = new(zipBytes);

        using (ZipArchive archive = new(verifyStream, ZipArchiveMode.Read, leaveOpen: true))
        {
            archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Should().NotBeNull();
            archive.GetEntry(AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments)!.Should().NotBeNull();
        }

        verifyStream.Position = 0;

        AzureExtractorPackageInventoryReadResult inventory =
            AzureExtractorPackageInventoryReader.TryReadFromZip(verifyStream);

        inventory.Succeeded.Should().BeTrue(inventory.Error ?? "inventory read failed");
        inventory.ForensicArmResourceDocumentsFilePresent.Should().BeTrue();

        AzureInventoryForensicArmResourceDocumentRow roundTripped =
            inventory.ForensicArmResourceDocuments.Should().ContainSingle().Subject;

        roundTripped.ResourceId.Should().Be(armId);
        roundTripped.DocumentJson.Should().Contain("minimumTlsVersion");
    }
}