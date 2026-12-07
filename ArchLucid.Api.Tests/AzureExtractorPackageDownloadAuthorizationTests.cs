using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Application.AzureExtractor;
using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.AzureExtractor;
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
///     FND-177: Azure extractor ZIP download must bind the active project scope before
///     returning package bytes or writing download audit.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureExtractorPackageDownloadAuthorizationTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task DownloadPackage_out_of_scope_returns_not_found_without_audit()
    {
        Guid packageId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        Mock<IAzureExtractorPackageRepository> packages = new(MockBehavior.Strict);
        packages
            .Setup(p => p.TryGetDownloadByPackageIdAsync(Scope, packageId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AzureExtractorPackageDownloadRecord?)null);
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        AzureExtractorUploadController sut = CreateController(packages.Object, audit.Object);

        IActionResult result = await sut.DownloadPackageAsync(packageId, CancellationToken.None);

        ObjectResult problem = result.Should().BeOfType<ObjectResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        packages.Verify(
            p => p.TryGetDownloadByPackageIdAsync(Scope, packageId, It.IsAny<CancellationToken>()),
            Times.Once);
        audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DownloadPackage_in_scope_returns_zip_and_audits_once()
    {
        Guid packageId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        Guid runId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        byte[] bytes = [0x50, 0x4B, 0x03, 0x04];
        Mock<IAzureExtractorPackageRepository> packages = new(MockBehavior.Strict);
        packages
            .Setup(p => p.TryGetDownloadByPackageIdAsync(Scope, packageId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureExtractorPackageDownloadRecord
            {
                PackageId = packageId,
                RunId = runId,
                OriginalFileName = "in-scope.zip",
                PackageBytes = bytes,
            });
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IActorContext> actor = new(MockBehavior.Strict);
        actor.Setup(a => a.GetActor()).Returns("operator@example.com");
        AzureExtractorUploadController sut = CreateController(packages.Object, audit.Object, actor.Object);

        IActionResult result = await sut.DownloadPackageAsync(packageId, CancellationToken.None);

        FileContentResult file = result.Should().BeOfType<FileContentResult>().Subject;
        file.FileContents.Should().Equal(bytes);
        file.ContentType.Should().Be("application/zip");
        file.FileDownloadName.Should().Be("in-scope.zip");
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.AzureExtractorPackageDownloaded
                    && e.TenantId == Scope.TenantId
                    && e.WorkspaceId == Scope.WorkspaceId
                    && e.ProjectId == Scope.ProjectId
                    && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static AzureExtractorUploadController CreateController(
        IAzureExtractorPackageRepository packages,
        IAuditService audit,
        IActorContext? actor = null)
    {
        Mock<IScopeContextProvider> scope = new(MockBehavior.Strict);
        scope.Setup(s => s.GetCurrentScope()).Returns(Scope);

        Mock<IAzureExtractorChunkSessionStore> chunkStore = new();
        chunkStore.Setup(c => c.IsAvailable).Returns(false);

        AzureExtractorChunkedUploadService chunkedUpload = new(
            scope.Object,
            chunkStore.Object,
            Mock.Of<IAzureExtractorIngestService>(),
            Options.Create(new AzureExtractorChunkUploadOptions()),
            NullLogger<AzureExtractorChunkedUploadService>.Instance);

        AzureExtractorUploadController controller = new(
            Mock.Of<IAzureExtractorIngestService>(),
            chunkedUpload,
            packages,
            actor ?? Mock.Of<IActorContext>(),
            scope.Object,
            audit,
            NullLogger<AzureExtractorUploadController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "fnd177-azure-package-download",
                },
            },
        };

        return controller;
    }
}
