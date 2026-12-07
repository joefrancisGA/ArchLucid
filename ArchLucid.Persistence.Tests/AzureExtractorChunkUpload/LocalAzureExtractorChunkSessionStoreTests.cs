using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.AzureExtractorChunkUpload;

using Moq;

namespace ArchLucid.Persistence.Tests.AzureExtractorChunkUpload;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class LocalAzureExtractorChunkSessionStoreTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Interrupted_chunk_write_does_not_publish_partial_bytes(bool replacing)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("archlucid-local-chunk-");
        try
        {
            (LocalAzureExtractorChunkSessionStore store, Guid sessionId) = await CreateSessionAsync(root);
            byte[] original = [1, 2, 3];
            if (replacing)
            {
                using MemoryStream previous = new(original);
                await store.StageChunkAsync(sessionId, 0, previous, CancellationToken.None);
            }

            using InterruptedChunkStream interrupted = new([9]);
            await Assert.ThrowsAsync<IOException>(
                () => store.StageChunkAsync(sessionId, 0, interrupted, CancellationToken.None));

            if (replacing)
            {
                (_, byte[] bytes) = await store.FinalizeAndReadAssemblyAsync(sessionId, CancellationToken.None);
                Assert.Equal(original, bytes);
            }
            else
            {
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => store.FinalizeAndReadAssemblyAsync(sessionId, CancellationToken.None));
            }

            Assert.Empty(root.EnumerateFiles("*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Successfully_restaged_chunk_replaces_its_previous_content()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("archlucid-local-chunk-");
        try
        {
            (LocalAzureExtractorChunkSessionStore store, Guid sessionId) = await CreateSessionAsync(root);
            using MemoryStream previous = new([1, 2, 3]);
            using MemoryStream replacement = new([7, 8]);
            await store.StageChunkAsync(sessionId, 0, previous, CancellationToken.None);
            await store.StageChunkAsync(sessionId, 0, replacement, CancellationToken.None);

            (_, byte[] bytes) = await store.FinalizeAndReadAssemblyAsync(sessionId, CancellationToken.None);

            Assert.Equal(new byte[] { 7, 8 }, bytes);
            Assert.Empty(root.EnumerateFiles("*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Canceled_delete_preserves_the_staged_session_for_an_uncanceled_retry()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("archlucid-local-chunk-");
        try
        {
            (LocalAzureExtractorChunkSessionStore store, Guid sessionId) = await CreateSessionAsync(root);
            byte[] content = [1, 2, 3];
            using MemoryStream chunk = new(content);
            await store.StageChunkAsync(sessionId, 0, chunk, CancellationToken.None);

            using CancellationTokenSource cancellation = new();
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => store.DeleteSessionAsync(sessionId, cancellation.Token));

            (_, byte[] assembled) = await store.FinalizeAndReadAssemblyAsync(sessionId, CancellationToken.None);
            Assert.Equal(content, assembled);

            await store.DeleteSessionAsync(sessionId, CancellationToken.None);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => store.FinalizeAndReadAssemblyAsync(sessionId, CancellationToken.None));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static async Task<(LocalAzureExtractorChunkSessionStore Store, Guid SessionId)> CreateSessionAsync(DirectoryInfo root)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(p => p.GetCurrentScope()).Returns(scope);
        LocalAzureExtractorChunkSessionStore store = new(
            root.FullName,
            scopes.Object,
            Microsoft.Extensions.Options.Options.Create(new AzureExtractorChunkUploadOptions()));
        AzureExtractorChunkSessionDescriptor descriptor = new(scope, "capture.zip", 1, declaredTotalBytes: null);
        return (store, await store.CreateSessionAsync(descriptor, CancellationToken.None));
    }

    private sealed class InterruptedChunkStream(byte[] content) : MemoryStream(content)
    {
        private bool started;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (started)
                return ValueTask.FromException<int>(new IOException("Simulated interrupted stream."));

            started = true;
            return base.ReadAsync(buffer, cancellationToken);
        }
    }
}
