using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryEventHubArmPathTests
{
    [Fact]
    public void TryGetEventHubName_parses_child_hub_segment()
    {
        const string hubId =
            "/subscriptions/s/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/ns/eventhubs/orders";

        AzureInventoryEventHubArmPath.TryGetEventHubName(hubId, out string hubName).Should().BeTrue();
        hubName.Should().Be("orders");
    }

    [Fact]
    public void TryGetNamespaceId_returns_parent_namespace_for_child_hub()
    {
        const string namespaceId =
            "/subscriptions/s/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/ns";
        const string hubId = $"{namespaceId}/eventhubs/orders";

        AzureInventoryEventHubArmPath.TryGetNamespaceId(hubId, out string parsedNamespace).Should().BeTrue();
        parsedNamespace.Should().Be(namespaceId);
    }

    [Theory]
    [InlineData("orders")]
    [InlineData("orders/authorizationRules/rule")]
    public void Parses_hub_after_eventhubs_resource_group(string hubPath)
    {
        const string namespaceId =
            "/subscriptions/s/resourceGroups/eventhubs/providers/Microsoft.EventHub/namespaces/ns";
        string hubId = $"{namespaceId}/EvEnThUbS/{hubPath}";

        AzureInventoryEventHubArmPath.TryGetEventHubName(hubId, out string hubName).Should().BeTrue();
        hubName.Should().Be("orders");
        AzureInventoryEventHubArmPath.TryGetNamespaceId(hubId, out string parsedNamespace).Should().BeTrue();
        parsedNamespace.Should().Be(namespaceId);
    }

    [Fact]
    public void Does_not_parse_bare_namespace_in_eventhubs_resource_group_as_a_hub()
    {
        const string namespaceId =
            "/subscriptions/s/resourceGroups/eventhubs/providers/Microsoft.EventHub/namespaces/ns";

        AzureInventoryEventHubArmPath.IsEventHubNamespaceOrChild(namespaceId).Should().BeTrue();
        AzureInventoryEventHubArmPath.TryGetEventHubName(namespaceId, out string hubName).Should().BeFalse();
        hubName.Should().BeEmpty();
        AzureInventoryEventHubArmPath.TryGetNamespaceId(namespaceId, out string parsedNamespace).Should().BeFalse();
        parsedNamespace.Should().BeEmpty();
    }
}
