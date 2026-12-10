using System.Text;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryForensicArmPropertyAutoFlattenerTests
{
    [Fact]
    public void Merge_adds_scalar_paths_without_overwriting_curated_keys()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            ["publicNetworkAccess"] = "Enabled",
        };

        const string document = """
            {
              "properties": {
                "publicNetworkAccess": "Disabled",
                "minimumTlsVersion": "TLS1_2",
                "networkAcls": {
                  "defaultAction": "Deny",
                  "bypass": "AzureServices"
                }
              }
            }
            """;

        AzureInventoryForensicArmPropertyAutoFlattener.MergeResult result =
            AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
                properties,
                "Microsoft.Storage/storageAccounts",
                document);

        result.AddedKeyCount.Should().BeGreaterThan(0);
        properties["publicNetworkAccess"].Should().Be("Enabled");
        properties["minimumTlsVersion"].Should().Be("TLS1_2");
        properties["networkAcls.defaultAction"].Should().Be("Deny");
        properties["networkAcls.bypass"].Should().Be("AzureServices");
    }

    [Fact]
    public void Merge_skips_runtime_namespace_except_app_service_allowlist()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase);

        const string document = """
            {
              "properties": {
                "siteConfig": {
                  "linuxFxVersion": "NODE|18-lts"
                }
              }
            }
            """;

        AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
            properties,
            "Microsoft.Compute/virtualMachines",
            document);

        properties.Keys.Should().NotContain(key => key.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase));
        properties["siteConfig.linuxFxVersion"].Should().Be("NODE|18-lts");
    }

    [Fact]
    public void Merge_sets_overflow_metadata_when_payload_cap_hit()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase);
        StringBuilder builder = new();
        builder.Append(
            """
            {
              "properties": {
            """);

        for (int index = 0; index < 400; index++)
        {
            builder.Append($"\"field{index}\": \"{new string('x', 200)}\",");
        }

        builder.Append("\"tailMarker\": \"end\"}}");

        AzureInventoryForensicArmPropertyAutoFlattener.MergeResult result =
            AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
                properties,
                "Microsoft.Storage/storageAccounts",
                builder.ToString());

        result.PayloadCapped.Should().BeTrue();
        properties[AzureInventoryForensicArmAutoFlattenConstants.PayloadCappedKey].Should().Be(bool.TrueString);
        properties[AzureInventoryForensicArmAutoFlattenConstants.OverflowEvidenceKey]
            .Should()
            .Be(AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments);
        properties.ContainsKey("tailMarker").Should().BeFalse();
    }

    [Fact]
    public void Merge_skips_unmanifested_forensic_keys_for_strict_manifest_storage_type()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase);

        const string document = """
            {
              "properties": {
                "minimumTlsVersion": "TLS1_2",
                "supportsHttpsTrafficOnly": true
              }
            }
            """;

        AzureInventoryForensicArmPropertyAutoFlattener.MergeResult result =
            AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
                properties,
                "Microsoft.Storage/storageAccounts",
                document);

        result.SkippedUnmanifestedKeyCount.Should().BeGreaterThan(0);
        properties.ContainsKey("minimumTlsVersion").Should().BeTrue();
        properties.ContainsKey("supportsHttpsTrafficOnly").Should().BeFalse();
    }
}