using ArchLucid.AgentRuntime;
using ArchLucid.Core.AiProviders;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Composition.AzureOpenAI;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Composition.Tests;

[Trait("Category", "Unit")]
public sealed class TenantAzureOpenAiCompletionClientFactoryTests
{
    [Fact]
    public async Task Feature_disabled_does_not_read_the_connection_or_credential()
    {
        Mock<ITenantAzureOpenAiConnectionRepository> repository = new(MockBehavior.Strict);
        Mock<ISecretProvider> secrets = new(MockBehavior.Strict);
        TenantAzureOpenAiCompletionClientFactory factory = CreateFactory(repository.Object, secrets.Object, false);

        (await factory.TryCreateAsync(Guid.NewGuid(), "Economy", "managed", CancellationToken.None))
            .Should().BeNull();
        repository.VerifyNoOtherCalls();
        secrets.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Enabled_connection_matches_the_named_tier_on_one_connection_snapshot()
    {
        Guid tenant = Guid.NewGuid();
        Mock<ITenantAzureOpenAiConnectionRepository> repository = new(MockBehavior.Strict);
        Mock<ISecretProvider> secrets = new(MockBehavior.Strict);
        repository.Setup(r => r.GetAsync(tenant, CancellationToken.None))
            .ReturnsAsync(new TenantAzureOpenAiConnectionRecord
            {
                TenantId = tenant,
                IsEnabled = true,
                Endpoint = "https://example.openai.azure.com",
                ApiKeyKeyVaultSecretName = "test-key",
                DeploymentsJson = """{"Economy":"customer-economy","default":"customer-default"}""",
            });
        secrets.Setup(r => r.GetSecretAsync("test-key", CancellationToken.None))
            .ReturnsAsync("synthetic-test-credential");
        TenantAzureOpenAiCompletionClientFactory factory = CreateFactory(repository.Object, secrets.Object, true);

        TenantAzureOpenAiClientSelection? selection = await factory.TryCreateAsync(
            tenant, "Economy", "managed", CancellationToken.None);

        selection.Should().NotBeNull();
        using AzureOpenAiCompletionClient client = selection!.Client;
        client.Descriptor.ModelId.Should().Be("customer-economy");
        selection.ProviderConnectionId.Should().Be(tenant.ToString("N"));
        selection.CacheLabel.Should().NotContain("synthetic-test-credential");
        repository.Verify(r => r.GetAsync(tenant, CancellationToken.None), Times.Once);
    }

    private static TenantAzureOpenAiCompletionClientFactory CreateFactory(
        ITenantAzureOpenAiConnectionRepository repository, ISecretProvider secretProvider, bool enabled)
    {
        Mock<IOptionsMonitor<AiUsageControlsOptions>> controls = new();
        controls.SetupGet(o => o.CurrentValue)
            .Returns(new AiUsageControlsOptions { AllowCustomerAiProvider = enabled });

        return new TenantAzureOpenAiCompletionClientFactory(
            repository,
            secretProvider,
            new ConfigurationBuilder().Build(),
            Options.Create(new AzureOpenAiOptions()),
            controls.Object,
            NullLogger<TenantAzureOpenAiCompletionClientFactory>.Instance,
            Mock.Of<ILlmCompletionOutputTruncationReporter>());
    }
}
