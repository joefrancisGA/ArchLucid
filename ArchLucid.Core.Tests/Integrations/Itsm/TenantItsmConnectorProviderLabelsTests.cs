using ArchLucid.Core.Integrations.Itsm;

namespace ArchLucid.Core.Tests.Integrations.Itsm;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantItsmConnectorProviderLabelsTests
{
    [Theory]
    [InlineData(TenantItsmConnectorProvider.Jira)]
    [InlineData(TenantItsmConnectorProvider.ServiceNow)]
    [InlineData(TenantItsmConnectorProvider.AzureBoards)]
    public void Provider_labels_round_trip_from_display_and_storage(TenantItsmConnectorProvider provider)
    {
        string display = TenantItsmConnectorConnectionUpsertValidation.ToProviderLabel(provider);
        string storage = TenantItsmConnectorConnectionUpsertValidation.ToProviderPersistenceLabel(provider);

        Assert.True(TenantItsmConnectorConnectionUpsertValidation.TryParseProvider(display, out var parsedDisplay, out _));
        Assert.True(TenantItsmConnectorConnectionUpsertValidation.TryParseProvider(storage, out var parsedStorage, out _));
        Assert.Equal(provider, parsedDisplay);
        Assert.Equal(provider, parsedStorage);
    }

    [Fact]
    public void Azure_boards_display_label_is_trimmed_and_case_insensitive()
    {
        Assert.True(TenantItsmConnectorConnectionUpsertValidation.TryParseProvider(
            " azure boards ", out var provider, out string? error));
        Assert.Equal(TenantItsmConnectorProvider.AzureBoards, provider);
        Assert.Null(error);
        Assert.Equal("AzureBoards", TenantItsmConnectorConnectionUpsertValidation.ToProviderPersistenceLabel(provider));
    }

    [Fact]
    public void An_unrecognized_provider_is_still_rejected()
    {
        Assert.False(TenantItsmConnectorConnectionUpsertValidation.TryParseProvider(
            "Unrecognized", out _, out string? error));
        Assert.Equal(TenantItsmConnectorConnectionUpsertValidation.ProviderRequiredMessage, error);
    }
}
