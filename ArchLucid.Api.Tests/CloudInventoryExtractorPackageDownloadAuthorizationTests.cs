using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Application.CloudInventoryExtractor;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.CloudInventoryExtractor;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.AzureExtractorChunkUpload;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

/// <summary>
///     FND-177: AWS/GCP inventory ZIP download must resolve through the current project scope
///     before returning package bytes or writing download audit.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CloudInventoryExtractorPackageDownloadAuthorizationTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Theory]
    [InlineData(CloudProvider.Aws)]
    [InlineData(CloudProvider.Gcp)]
    public async Task DownloadPackage_out_of_scope_returns_not_found_without_audit(CloudProvider provider)
    {
        Guid packageId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        Mock<ICloudInventoryExtractorPackageRepository> packages = new(MockBehavior.Strict);
        packages
            .Setup(p => p.TryGetDownloadByPackageIdAsync(
                Scope,
                provider,
                packageId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CloudInventoryExtractorPackageDownloadRecord?)null);
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        CloudInventoryExtractorUploadController sut = CreateController(packages.Object, audit.Object);

        IActionResult result = provider == CloudProvider.Aws
            ? await sut.DownloadAwsPackageAsync(packageId, CancellationToken.None)
            : await sut.DownloadGcpPackageAsync(packageId, CancellationToken.None);

        ObjectResult problem = result.Should().BeOfType<ObjectResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        packages.Verify(
            p => p.TryGetDownloadByPackageIdAsync(
                Scope,
                provider,
                packageId,
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(CloudProvider.Aws)]
    [InlineData(CloudProvider.Gcp)]
    public async Task DownloadPackage_in_scope_returns_zip_and_audits_once(CloudProvider provider)
    {
        Guid packageId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        Guid runId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        byte[] bytes = [0x50, 0x4B, 0x05, 0x06];
        Mock<ICloudInventoryExtractorPackageRepository> packages = new(MockBehavior.Strict);
        packages
            .Setup(p => p.TryGetDownloadByPackageIdAsync(
                Scope,
                provider,
                packageId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CloudInventoryExtractorPackageDownloadRecord
            {
                PackageId = packageId,
                RunId = runId,
                OriginalFileName = "in-scope-cloud.zip",
                PackageBytes = bytes,
            });
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IActorContext> actor = new(MockBehavior.Strict);
        actor.Setup(a => a.GetActor()).Returns("operator@example.com");
        CloudInventoryExtractorUploadController sut = CreateController(packages.Object, audit.Object, actor.Object);

        IActionResult result = provider == CloudProvider.Aws
            ? await sut.DownloadAwsPackageAsync(packageId, CancellationToken.None)
            : await sut.DownloadGcpPackageAsync(packageId, CancellationToken.None);

        FileContentResult file = result.Should().BeOfType<FileContentResult>().Subject;
        file.FileContents.Should().Equal(bytes);
        file.ContentType.Should().Be("application/zip");
        file.FileDownloadName.Should().Be("in-scope-cloud.zip");
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.CloudInventoryExtractorPackageDownloaded
                    && e.TenantId == Scope.TenantId
                    && e.WorkspaceId == Scope.WorkspaceId
                    && e.ProjectId == Scope.ProjectId
                    && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static CloudInventoryExtractorUploadController CreateController(
        ICloudInventoryExtractorPackageRepository packages,
        IAuditService audit,
        IActorContext? actor = null)
    {
        Mock<IScopeContextProvider> scope = new(MockBehavior.Strict);
        scope.Setup(s => s.GetCurrentScope()).Returns(Scope);

        Mock<IAzureExtractorChunkSessionStore> chunkStore = new();
        chunkStore.Setup(c => c.IsAvailable).Returns(false);

        CloudInventoryExtractorChunkedUploadService chunkedUpload = new(
            scope.Object,
            chunkStore.Object,
            Mock.Of<ICloudInventoryExtractorIngestService>(),
            Options.Create(new AzureExtractorChunkUploadOptions()),
            NullLogger<CloudInventoryExtractorChunkedUploadService>.Instance);

        return new CloudInventoryExtractorUploadController(
            Mock.Of<ICloudInventoryExtractorIngestService>(),
            chunkedUpload,
            packages,
            actor ?? Mock.Of<IActorContext>(),
            scope.Object,
            audit,
            NullLogger<CloudInventoryExtractorUploadController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "fnd177-cloud-package-download",
                },
            },
        };
    }
}
