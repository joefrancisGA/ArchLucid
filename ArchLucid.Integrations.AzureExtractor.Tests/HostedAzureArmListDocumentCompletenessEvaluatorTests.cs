using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureArmListDocumentCompletenessEvaluatorTests
{
    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_are_missing()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts" }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_only_contain_provisioning_state()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts", "properties": { "provisioningState": "Succeeded" } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_only_contain_status_fields()
    {
        const string json = """
            { "properties": { "provisioningState": "Succeeded", "state": "Ready", "status": "Active" } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_contain_only_trivial_nested_objects()
    {
        const string json = """
            { "properties": { "provisioningState": "Succeeded", "networkAcls": {}, "routingPreference": { } } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_false_when_properties_include_non_provisioning_fields()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts", "properties": { "provisioningState": "Succeeded", "supportsHttpsTrafficOnly": true } }
            """;

        Assert.False(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }
}