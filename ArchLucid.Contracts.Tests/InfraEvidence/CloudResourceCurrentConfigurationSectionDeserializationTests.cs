using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceCurrentConfigurationSectionDeserializationTests
{
    private static readonly Guid SnapshotId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private const string LookupJson = """
        {
          "properties": { "ResourceKind": "storage" },
          "tags": { "Owner": "platform" }
        }
        """;

    [Fact]
    public void Deserialize_null_properties_and_tags_yields_empty_dictionaries_not_null()
    {
        const string json = """
            {
              "snapshotId": "00000000-0000-0000-0000-000000000001",
              "azureResourceId": "/subscriptions/x",
              "resourceType": "Microsoft.Storage/storageAccounts",
              "properties": null,
              "tags": null
            }
            """;

        CloudResourceCurrentConfigurationSection? result =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SnapshotId.Should().Be(SnapshotId);
        result.AzureResourceId.Should().Be("/subscriptions/x");
        result.ResourceType.Should().Be("Microsoft.Storage/storageAccounts");
        result.Properties.Should().NotBeNull().And.BeEmpty();
        result.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_section_defaults()
    {
        const string json = "{}";

        CloudResourceCurrentConfigurationSection? result =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(json, ContractJson.Default);

        result.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        result!.SnapshotId.Should().Be(Guid.Empty);
        result.AzureResourceId.Should().BeEmpty();
        result.ResourceType.Should().BeEmpty();
        result.ResourceGroup.Should().BeNull();
        result.Region.Should().BeNull();
        result.Properties.Should().NotBeNull().And.BeEmpty();
        result.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_case_insensitive_lookup_for_properties_and_tags()
    {
        CloudResourceCurrentConfigurationSection? result =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(LookupJson, ContractJson.Default);

        result.Should().NotBeNull();
        AssertCaseInsensitiveLookup(result!);
    }

    [Fact]
    public void Deserialize_retains_first_value_for_case_variant_keys()
    {
        const string json = """
            {
              "properties": { "ResourceKind": "storage", "resourcekind": "ignored" },
              "tags": { "Owner": "platform", "owner": "ignored" }
            }
            """;

        CloudResourceCurrentConfigurationSection? result =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Properties.Should().ContainSingle();
        result.Properties["resourcekind"].Should().Be("storage");
        result.Tags.Should().ContainSingle();
        result.Tags["owner"].Should().Be("platform");
    }

    [Fact]
    public void Deserialize_round_trips_case_insensitive_lookup()
    {
        CloudResourceCurrentConfigurationSection? result =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(LookupJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        CloudResourceCurrentConfigurationSection? restored =
            JsonSerializer.Deserialize<CloudResourceCurrentConfigurationSection>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertCaseInsensitiveLookup(restored!);
    }

    private static void AssertCaseInsensitiveLookup(CloudResourceCurrentConfigurationSection result)
    {
        result.Properties["resourcekind"].Should().Be("storage");
        result.Tags["owner"].Should().Be("platform");
        // Omitted identity fields stay at their initializers, and Default omits the null ones.
        result.SnapshotId.Should().Be(Guid.Empty);
        result.AzureResourceId.Should().BeEmpty();
        result.ResourceType.Should().BeEmpty();
        result.ResourceGroup.Should().BeNull();
        result.Region.Should().BeNull();
    }
}
