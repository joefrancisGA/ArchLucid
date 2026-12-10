using ArchLucid.Application.Exports;
using ArchLucid.Application.InfraEvidence.Branding;
using ArchLucid.Application.Support;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Support;
using ArchLucid.Persistence.BlobStore;

using Moq;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class TenantArtifactBytesConsumersTests
{
    [Fact]
    public async Task Branding_keeps_the_logical_reference_when_the_provider_returns_a_uri()
    {
        Guid assetId = Guid.NewGuid();
        string path = $"assets/{assetId:N}.png";
        byte[] content = [1, 2, 3];
        using CancellationTokenSource cancellation = new();
        Mock<ITenantArtifactBytesStore> bytes = new(MockBehavior.Strict);
        bytes.Setup(store => store.WriteAsync("tenant-branding", path, content, "image/png", cancellation.Token))
            .ReturnsAsync("https://store.example/tenant-branding/blob");
        bytes.Setup(store => store.TryReadAsync("tenant-branding", path, cancellation.Token)).ReturnsAsync(content);
        TenantBrandAssetBlobStore branding = new(bytes.Object);

        Assert.Equal(path, await branding.WriteAsync(assetId, ".png", "image/png", content, cancellation.Token));
        Assert.Equal(content, await branding.TryReadAsync(path, cancellation.Token));
    }

    [Fact]
    public async Task Cover_logo_keeps_mime_type_and_reads_the_legacy_name_when_the_current_object_is_missing()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0xFF, 0xD9];
        using CancellationTokenSource cancellation = new();
        Mock<ITenantArtifactBytesStore> bytes = new(MockBehavior.Strict);
        bytes.Setup(store => store.WriteAsync("tenant-branding", "assets/cover-logo", jpeg, "image/jpeg",
                cancellation.Token))
            .ReturnsAsync("https://store.example/tenant-branding/blob");
        bytes.Setup(store => store.TryReadAsync("tenant-branding", "assets/cover-logo", cancellation.Token))
            .ReturnsAsync((byte[]?)null);
        bytes.Setup(store => store.TryReadAsync("tenant-branding", "assets/cover-logo.png", cancellation.Token))
            .ReturnsAsync((byte[]?)null);
        bytes.Setup(store => store.TryReadAsync("tenant-branding", "assets/cover-logo.jpg", cancellation.Token))
            .ReturnsAsync(jpeg);
        TenantReviewBoardCoverLogoStore logos = new(bytes.Object);

        await logos.UploadAsync(jpeg, cancellation.Token);
        Assert.Equal(jpeg, await logos.TryGetBytesAsync(cancellation.Token));
    }

    [Fact]
    public async Task Support_bundle_keeps_the_storage_uri_and_does_not_write_empty_bundles()
    {
        Guid reportId = Guid.NewGuid();
        const string fileName = "bundle.zip";
        const string uri = "https://store.example/support/bundle.zip";
        byte[] zip = [0x50, 0x4B];
        using CancellationTokenSource cancellation = new();
        Mock<ITenantArtifactBytesStore> bytes = new(MockBehavior.Strict);
        bytes.Setup(store => store.WriteAsync(SupportProblemReportBundleBlobPaths.ContainerName,
                SupportProblemReportBundleBlobPaths.RelativePath(reportId, fileName), zip, "application/zip",
                cancellation.Token))
            .ReturnsAsync(uri);
        SupportProblemReportBundleStore bundles = new(bytes.Object);

        Assert.Null(await bundles.TryStoreAsync(reportId, [], fileName, cancellation.Token));
        Assert.Equal(uri, await bundles.TryStoreAsync(reportId, zip, fileName, cancellation.Token));
    }
}
