using ArchLucid.Core.IntegrationSecrets;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Secrets;
using ArchLucid.Retrieval.FineTuning.Models;
using ArchLucid.Retrieval.FineTuning.Orchestration;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

/// <summary>FND-198: vendor-neutral ports accept non-Azure test doubles from host composition style registration.</summary>
[Trait("Suite", "Architecture")]
public sealed class Fnd198VendorNeutralPortRegistrationTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task Service_provider_resolves_fake_vendor_neutral_ports_without_azure_sdk_types()
    {
        ServiceCollection services = [];
        services.AddSingleton<IEmbeddingGenerationClient, FakeEmbeddingGenerationClient>();
        services.AddSingleton<IFineTuningJobSubmissionClient, FakeFineTuningJobSubmissionClient>();
        services.AddSingleton<ITenantRegionalArtifactBlobClient, FakeTenantRegionalArtifactBlobClient>();
        services.AddSingleton<ISecretProviderBackend, FakeSecretProviderBackend>();
        services.AddSingleton<ISecretProvider>(static sp =>
            sp.GetRequiredService<ISecretProviderBackend>()
                .CreateSecretProvider(sp, new ArchLucidSecretOptions { Provider = FakeSecretProviderBackend.Kind }));

        ServiceProviderOptions options = new() { ValidateOnBuild = true, ValidateScopes = true };

        using ServiceProvider provider = services.BuildServiceProvider(options);

        provider.GetRequiredService<IEmbeddingGenerationClient>().Should().BeOfType<FakeEmbeddingGenerationClient>();
        provider.GetRequiredService<IFineTuningJobSubmissionClient>().Should().BeOfType<FakeFineTuningJobSubmissionClient>();
        provider.GetRequiredService<ITenantRegionalArtifactBlobClient>().Should().BeOfType<FakeTenantRegionalArtifactBlobClient>();
        string? secret = await provider.GetRequiredService<ISecretProvider>().GetSecretAsync("probe", CancellationToken.None);
        secret.Should().Be("fake");
    }

    private sealed class FakeEmbeddingGenerationClient : IEmbeddingGenerationClient
    {
        public Task<float[]> EmbedAsync(string text, CancellationToken ct) => Task.FromResult(new float[] { 1f });

        public Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<float[]>>([]);
    }

    private sealed class FakeFineTuningJobSubmissionClient : IFineTuningJobSubmissionClient
    {
        public bool IsConfigured => true;

        public Task<FineTunedModelRegistryEntry> SubmitJobAsync(
            Guid tenantId,
            string trainingJsonl,
            string baseModelDeploymentName,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                new FineTunedModelRegistryEntry
                {
                    TenantId = tenantId,
                    BaseModelDeploymentName = baseModelDeploymentName,
                    AzureFineTuningJobId = "fake-job",
                });
    }

    private sealed class FakeTenantRegionalArtifactBlobClient : ITenantRegionalArtifactBlobClient
    {
        public Task EnsureContainerExistsAsync(string containerName, CancellationToken ct) => Task.CompletedTask;

        public Task UploadAsync(string containerName, string blobName, BinaryData content, string? contentType, CancellationToken ct) =>
            Task.CompletedTask;

        public Task<bool> BlobExistsAsync(string containerName, string blobName, CancellationToken ct) => Task.FromResult(false);

        public Task<byte[]?> TryDownloadAsync(string containerName, string blobName, CancellationToken ct) =>
            Task.FromResult<byte[]?>(null);

        public Task<string?> TryGetBlobAbsoluteUriAsync(string containerName, string blobName, CancellationToken ct) =>
            Task.FromResult<string?>("https://fake.example/container/blob");

        public Task<string?> TryReadTextByAbsoluteUriAsync(string blobAbsoluteUri, CancellationToken ct) =>
            Task.FromResult<string?>(null);
    }

    private sealed class FakeSecretProviderBackend : ISecretProviderBackend
    {
        internal static SecretProviderKind Kind => SecretProviderKind.EnvironmentVariable;

        SecretProviderKind ISecretProviderBackend.Kind => Kind;

        public ISecretProvider CreateSecretProvider(IServiceProvider serviceProvider, ArchLucidSecretOptions options) =>
            new FakeSecretProvider();

        public IIntegrationSecretWriter CreateIntegrationSecretWriter(
            IServiceProvider serviceProvider,
            ArchLucidSecretOptions options) =>
            new FakeIntegrationSecretWriter();
    }

    private sealed class FakeSecretProvider : ISecretProvider
    {
        public Task<string?> GetSecretAsync(string secretName, CancellationToken ct) => Task.FromResult<string?>("fake");
    }

    private sealed class FakeIntegrationSecretWriter : IIntegrationSecretWriter
    {
        public Task<bool> TryUpsertSecretAsync(string secretName, string secretValue, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }
}