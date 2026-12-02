using ArchLucid.Host.Core.Configuration.IntegrationSecrets;

using Azure;
using Azure.Security.KeyVault.Secrets;

using Microsoft.Extensions.Caching.Memory;

using Moq;

namespace ArchLucid.Host.Core.Tests.Configuration.IntegrationSecrets;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class IntegrationSecretWriterCancellationTests
{
    private const string Name = "integration-secret-test";
    private const string Value = "fixture-value";

    [Fact]
    public async Task In_memory_writer_does_not_change_the_store_after_cancellation()
    {
        InMemoryIntegrationSecretStore store = new();
        store.Upsert(Name, "previous-value");
        InMemoryIntegrationSecretWriter writer = new(store);
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => writer.TryUpsertSecretAsync(Name, Value, cancellation.Token));
        Assert.True(store.TryGet(Name, out string? saved));
        Assert.Equal("previous-value", saved);
    }

    [Fact]
    public async Task Key_vault_writer_does_not_call_the_provider_for_a_canceled_request()
    {
        using MemoryCache cache = new(new MemoryCacheOptions());
        Mock<SecretClient> client = new(MockBehavior.Strict);
        KeyVaultIntegrationSecretWriter writer = new(client.Object, cache);
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => writer.TryUpsertSecretAsync(Name, Value, cancellation.Token));
        client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Key_vault_writer_propagates_cancellation_that_occurs_in_flight()
    {
        using MemoryCache cache = new(new MemoryCacheOptions());
        cache.Set("kv:" + Name, "previous-value");
        using CancellationTokenSource cancellation = new();
        Mock<SecretClient> client = new(MockBehavior.Strict);
        client.Setup(vault => vault.SetSecretAsync(Name, Value, cancellation.Token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<Response<KeyVaultSecret>>(cancellation.Token);
            });

        KeyVaultIntegrationSecretWriter writer = new(client.Object, cache);

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => writer.TryUpsertSecretAsync(Name, Value, cancellation.Token));
        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.Equal("previous-value", cache.Get<string>("kv:" + Name));
    }

    [Fact]
    public async Task Key_vault_writer_keeps_failure_result_when_provider_fails_without_caller_cancellation()
    {
        using MemoryCache cache = new(new MemoryCacheOptions());
        cache.Set("kv:" + Name, "previous-value");
        Mock<SecretClient> client = new(MockBehavior.Strict);
        client.Setup(vault => vault.SetSecretAsync(Name, Value, CancellationToken.None))
            .ThrowsAsync(new RequestFailedException(503, "Fixture provider unavailable."));
        KeyVaultIntegrationSecretWriter writer = new(client.Object, cache);

        Assert.False(await writer.TryUpsertSecretAsync(Name, Value, CancellationToken.None));
        Assert.Equal("previous-value", cache.Get<string>("kv:" + Name));
    }

    [Fact]
    public async Task Key_vault_writer_trims_name_and_invalidates_old_cache_entry_on_success()
    {
        using MemoryCache cache = new(new MemoryCacheOptions());
        cache.Set("kv:" + Name, "previous-value");
        Mock<SecretClient> client = new(MockBehavior.Strict);
        using CancellationTokenSource request = new();
        client.Setup(vault => vault.SetSecretAsync(Name, Value, request.Token))
            .ReturnsAsync(Response.FromValue(new KeyVaultSecret(Name, Value), Mock.Of<Response>()));
        KeyVaultIntegrationSecretWriter writer = new(client.Object, cache);

        Assert.True(await writer.TryUpsertSecretAsync(" " + Name + " ", Value, request.Token));
        Assert.False(cache.TryGetValue("kv:" + Name, out _));
    }
}
