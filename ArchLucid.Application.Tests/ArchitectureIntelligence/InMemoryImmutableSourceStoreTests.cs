using System.Text;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InMemoryImmutableSourceStoreTests
{
    [Fact]
    public async Task StoreAsync_with_pre_canceled_token_does_not_add_an_artifact()
    {
        IImmutableSourceStore store = new InMemoryImmutableSourceStore();
        ImmutableSourceArtifact artifact = CreateArtifact();
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.StoreAsync(artifact, Encoding.UTF8.GetBytes("new source"), cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Null(store.GetById(artifact.ArtifactId));
        Assert.Empty(store.ListByTenant(artifact.TenantId));
    }

    [Fact]
    public async Task StoreAsync_with_pre_canceled_token_keeps_existing_source_content()
    {
        IImmutableSourceStore store = new InMemoryImmutableSourceStore();
        ImmutableSourceArtifact artifact = CreateArtifact();
        await store.StoreAsync(artifact, Encoding.UTF8.GetBytes("recorded source"));
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.StoreAsync(artifact, Encoding.UTF8.GetBytes("replacement source"), cancellation.Token));

        Assert.Equal("recorded source", await store.TryReadSourceExcerptAsync(artifact.ArtifactId));
        Assert.True(await store.VerifyIntegrityAsync(artifact.ArtifactId));
        Assert.Single(store.ListByTenant(artifact.TenantId));
    }

    [Fact]
    public async Task StoreAsync_with_active_token_stores_content_and_its_integrity_hash()
    {
        IImmutableSourceStore store = new InMemoryImmutableSourceStore();
        ImmutableSourceArtifact artifact = CreateArtifact();
        using CancellationTokenSource cancellation = new();

        ImmutableSourceArtifact stored =
            await store.StoreAsync(artifact, Encoding.UTF8.GetBytes("abc"), cancellation.Token);

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", stored.ContentSha256);
        Assert.Equal("abc", await store.TryReadSourceExcerptAsync(artifact.ArtifactId, cancellationToken: cancellation.Token));
    }

    private static ImmutableSourceArtifact CreateArtifact() => new()
    {
        ArtifactId = "artifact-1",
        TenantId = "tenant-1",
        ContentType = "text/plain",
        Version = "v1",
    };
}
