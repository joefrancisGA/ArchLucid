using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryAdfExternalSourceNodeFactoryTests
{
    private const string FactoryId =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";

    [Fact]
    public void BuildNodeKey_is_factory_scoped_and_stable()
    {
        string first = AzureInventoryAdfExternalSourceNodeFactory.BuildNodeKey(FactoryId, "SapLS");
        string second = AzureInventoryAdfExternalSourceNodeFactory.BuildNodeKey(FactoryId, "SapLS");

        first.Should().Be(second);
        first.Should().StartWith(AzureInventoryAdfExternalSourceNodeFactory.NodeKeyPrefix);
        first.Should().Contain("|SapLS");
    }

    [Fact]
    public void BuildDisplayLabel_uses_type_and_host()
    {
        AzureInventoryAdfExternalSourceNodeFactory.BuildDisplayLabel("SapTable", "sap.example.com")
            .Should()
            .Be("SapTable (sap.example.com)");
    }

    [Theory]
    [InlineData("\U00020000")]
    [InlineData("e\u0301")]
    public void BuildDisplayLabel_does_not_split_visible_host_text(string boundaryText)
    {
        string prefix = $"{new string('a', 59)}.{new string('b', 59)}";
        string host = $"{prefix}{boundaryText}.example";

        AzureInventoryAdfExternalSourceNodeFactory.BuildDisplayLabel("Sftp", host)
            .Should()
            .Be($"Sftp ({prefix})");
    }

    [Fact]
    public void CreateGraphNode_keeps_exact_bounded_host_for_topology_matching()
    {
        string prefix = $"{new string('a', 60)}.{new string('b', 60)}";
        string firstHost = $"{prefix}.east.example";
        string secondHost = $"{prefix}.west.example";

        GraphNode first = AzureInventoryAdfExternalSourceNodeFactory.CreateGraphNode(
            "adf-external:first", "First", "Sftp", firstHost);
        GraphNode second = AzureInventoryAdfExternalSourceNodeFactory.CreateGraphNode(
            "adf-external:second", "Second", "Sftp", secondHost);

        first.Properties[AzureInventoryAdfExternalSourceNodeFactory.ExternalTargetHostPropertyKey]
            .Should().Be(firstHost);
        second.Properties[AzureInventoryAdfExternalSourceNodeFactory.ExternalTargetHostPropertyKey]
            .Should().Be(secondHost);
    }

    [Theory]
    [InlineData(253, true)]
    [InlineData(254, false)]
    public void CreateGraphNode_does_not_create_an_identity_from_an_oversize_host(int hostLength, bool hasIdentity)
    {
        string prefix = $"{new string('a', 61)}.{new string('b', 61)}.{new string('c', 61)}.";
        string host = $"{prefix}{new string('d', hostLength - prefix.Length - ".example".Length)}.example";
        GraphNode node = AzureInventoryAdfExternalSourceNodeFactory.CreateGraphNode(
            "adf-external:host", "Linked service", "Sftp", host);

        bool stored = node.Properties.TryGetValue(
            AzureInventoryAdfExternalSourceNodeFactory.ExternalTargetHostPropertyKey, out string? text);

        stored.Should().Be(hasIdentity);
        if (hasIdentity)
        {
            text.Should().Be(host);
        }
    }

    [Fact]
    public void BuildDisplayLabel_falls_back_when_type_missing()
    {
        AzureInventoryAdfExternalSourceNodeFactory.BuildDisplayLabel(null, "sap.example.com")
            .Should()
            .Be("Linked service type was not stored (sap.example.com)");
    }

    [Fact]
    public void BuildDisplayLabel_states_missing_target_host()
    {
        AzureInventoryAdfExternalSourceNodeFactory.BuildDisplayLabel("SapTable", null)
            .Should()
            .Be("SapTable. Target host was not stored.");
    }

    [Fact]
    public void Two_factories_with_same_linked_service_name_produce_two_node_keys()
    {
        const string otherFactoryId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf2";

        string first = AzureInventoryAdfExternalSourceNodeFactory.BuildNodeKey(FactoryId, "SapLS");
        string second = AzureInventoryAdfExternalSourceNodeFactory.BuildNodeKey(otherFactoryId, "SapLS");

        first.Should().NotBe(second);
    }

    [Fact]
    public void TryResolveExternalTargetArmId_returns_false_for_collection_failed_rows()
    {
        AzureInventoryAdfLinkedServiceRow row = new()
        {
            FactoryResourceId = FactoryId,
            LinkedServiceName = "_collection_failed",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.TargetUnresolved,
        };

        AzureInventoryAdfExternalSourceNodeFactory.TryResolveExternalTargetArmId(row, out string _)
            .Should()
            .BeFalse();
    }
}
