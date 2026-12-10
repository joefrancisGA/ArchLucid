using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;

using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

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
        Mock<BlobServiceClient> service = new(MockBehavior.Strict);
        Mock<BlobContainerClient> container = new(MockBehavior.Strict);
        Mock<BlobClient> blob = new(MockBehavior.Strict);
        regional.Setup(clients => clients.GetArtifactsBlobServiceClientAsync(tenantId, cancellation.Token))
            .ReturnsAsync(service.Object);
        service.Setup(client => client.GetBlobContainerClient("branding")).Returns(container.Object);
        container.Setup(client => client.GetBlobClient($"{tenantId:D}/assets/logo.png")).Returns(blob.Object);
        blob.Setup(client => client.ExistsAsync(cancellation.Token))
            .ReturnsAsync(Response.FromValue(false, Mock.Of<Response>()));
        AzureTenantArtifactBytesStore store = new(regional.Object, scope.Object);

        Assert.Null(await store.TryReadAsync("Branding", "assets/logo.png", cancellation.Token));
        blob.Verify(client => client.ExistsAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task Write_and_read_preserve_bytes_content_type_and_storage_uri()
    {
        Guid tenantId = Guid.NewGuid();
        byte[] content = [1, 2, 3];
        Uri uri = new($"https://blob.example/branding/{tenantId:D}/assets/logo.png");
        using CancellationTokenSource cancellation = new();
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenantId });
        Mock<ITenantRegionalArtifactBlobClients> regional = new(MockBehavior.Strict);
        Mock<BlobServiceClient> service = new(MockBehavior.Strict);
        Mock<BlobContainerClient> container = new(MockBehavior.Strict);
        Mock<BlobClient> blob = new(MockBehavior.Strict);
        regional.Setup(clients => clients.GetArtifactsBlobServiceClientAsync(tenantId, cancellation.Token))
            .ReturnsAsync(service.Object);
        service.Setup(client => client.GetBlobContainerClient("branding")).Returns(container.Object);
        container.Setup(client => client.GetBlobClient($"{tenantId:D}/assets/logo.png")).Returns(blob.Object);
        container.Setup(client => client.CreateIfNotExistsAsync(PublicAccessType.None, null, null, cancellation.Token))
            .ReturnsAsync(Mock.Of<Response<BlobContainerInfo>>());
        blob.SetupGet(client => client.Uri).Returns(uri);
        blob.Setup(client => client.UploadAsync(
                It.Is<BinaryData>(data => data.ToArray().SequenceEqual(content)),
                It.Is<BlobUploadOptions>(options => options.HttpHeaders.ContentType == "image/png"),
                cancellation.Token))
            .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());
        blob.Setup(client => client.ExistsAsync(cancellation.Token))
            .ReturnsAsync(Response.FromValue(true, Mock.Of<Response>()));
        blob.Setup(client => client.DownloadContentAsync(cancellation.Token))
            .ReturnsAsync(Response.FromValue(
                BlobsModelFactory.BlobDownloadResult(new BinaryData(content), null), Mock.Of<Response>()));
        AzureTenantArtifactBytesStore store = new(regional.Object, scope.Object);

        Assert.Equal(uri.AbsoluteUri, await store.WriteAsync("Branding", "assets/logo.png", content, "image/png", cancellation.Token));
        Assert.Equal(content, await store.TryReadAsync("Branding", "assets/logo.png", cancellation.Token));
        blob.Verify(client => client.UploadAsync(It.IsAny<BinaryData>(), It.IsAny<BlobUploadOptions>(), cancellation.Token), Times.Once);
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
