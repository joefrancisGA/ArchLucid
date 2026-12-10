using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;

using Moq;

namespace ArchLucid.Persistence.Tests.BlobStore;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureTenantArtifactBytesStoreTests
{
    [Fact]
    public async Task Read_routes_and_prefixes_with_the_same_tenant()
    {
        Guid tenantId = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenantId });
        Mock<ITenantRegionalArtifactBlobClients> regional = new(MockBehavior.Strict);
        Mock<ITenantRegionalArtifactBlobClient> blobClient = new(MockBehavior.Strict);
        regional.Setup(clients => clients.GetArtifactsBlobClientAsync(tenantId, cancellation.Token))
            .ReturnsAsync(blobClient.Object);
        blobClient.Setup(client => client.TryDownloadAsync("branding", $"{tenantId:D}/assets/logo.png", cancellation.Token))
            .ReturnsAsync((byte[]?)null);
        AzureTenantArtifactBytesStore store = new(regional.Object, scope.Object);

        Assert.Null(await store.TryReadAsync("Branding", "assets/logo.png", cancellation.Token));
        blobClient.Verify(
            client => client.TryDownloadAsync("branding", $"{tenantId:D}/assets/logo.png", cancellation.Token),
            Times.Once);
    }

    [Fact]
    public async Task Write_and_read_preserve_bytes_content_type_and_storage_uri()
    {
        Guid tenantId = Guid.NewGuid();
        byte[] content = [1, 2, 3];
        string uri = $"https://blob.example/branding/{tenantId:D}/assets/logo.png";
        using CancellationTokenSource cancellation = new();
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenantId });
        Mock<ITenantRegionalArtifactBlobClients> regional = new(MockBehavior.Strict);
        Mock<ITenantRegionalArtifactBlobClient> blobClient = new(MockBehavior.Strict);
        regional.Setup(clients => clients.GetArtifactsBlobClientAsync(tenantId, cancellation.Token))
            .ReturnsAsync(blobClient.Object);
        blobClient.Setup(client => client.EnsureContainerExistsAsync("branding", cancellation.Token))
            .Returns(Task.CompletedTask);
        blobClient.Setup(client => client.UploadAsync(
                "branding",
                $"{tenantId:D}/assets/logo.png",
                It.Is<BinaryData>(data => data.ToArray().SequenceEqual(content)),
                "image/png",
                cancellation.Token))
            .Returns(Task.CompletedTask);
        blobClient.Setup(client => client.TryGetBlobAbsoluteUriAsync("branding", $"{tenantId:D}/assets/logo.png", cancellation.Token))
            .ReturnsAsync(uri);
        blobClient.Setup(client => client.TryDownloadAsync("branding", $"{tenantId:D}/assets/logo.png", cancellation.Token))
            .ReturnsAsync(content);
        AzureTenantArtifactBytesStore store = new(regional.Object, scope.Object);

        Assert.Equal(uri, await store.WriteAsync("Branding", "assets/logo.png", content, "image/png", cancellation.Token));
        Assert.Equal(content, await store.TryReadAsync("Branding", "assets/logo.png", cancellation.Token));
        blobClient.Verify(
            client => client.UploadAsync(
                "branding",
                $"{tenantId:D}/assets/logo.png",
                It.IsAny<BinaryData>(),
                "image/png",
                cancellation.Token),
            Times.Once);
    }

    [Theory]
    [InlineData("../other/logo.png")]
    [InlineData("/assets/logo.png")]
    public async Task Unsafe_logical_path_is_rejected_before_requesting_a_client(string logicalName)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = Guid.NewGuid() });
        Mock<ITenantRegionalArtifactBlobClients> regional = new(MockBehavior.Strict);
        AzureTenantArtifactBytesStore store = new(regional.Object, scope.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.TryReadAsync("branding", logicalName, CancellationToken.None));

        regional.VerifyNoOtherCalls();
    }
}