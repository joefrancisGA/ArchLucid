using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpContentSafetyInventoryProbeTests
{
    [Fact]
    public void IsAnyCognitiveAccountContentSafetyEnabled_returns_true_when_property_present()
    {
        Guid cognitiveRowId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        AzureInventorySnapshotDetailReadModel detail = new()
        {
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = cognitiveRowId,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1",
                },
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = cognitiveRowId,
                    PropertyKey = "properties.contentSafety.enabled",
                    PropertyValue = "true",
                },
            ],
        };

        AgenticAiMcpContentSafetyInventoryProbe.IsAnyCognitiveAccountContentSafetyEnabled(detail).Should().BeTrue();
    }

    [Fact]
    public void IsAnyCognitiveAccountContentSafetyEnabled_returns_false_for_non_cognitive_resources()
    {
        Guid storageRowId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        AzureInventorySnapshotDetailReadModel detail = new()
        {
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
                },
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = storageRowId,
                    PropertyKey = "properties.contentSafety.enabled",
                    PropertyValue = "true",
                },
            ],
        };

        AgenticAiMcpContentSafetyInventoryProbe.IsAnyCognitiveAccountContentSafetyEnabled(detail).Should().BeFalse();
    }
}