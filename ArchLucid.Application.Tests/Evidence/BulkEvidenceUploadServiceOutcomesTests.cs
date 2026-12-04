using ArchLucid.Application.Common;
using ArchLucid.Application.Evidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Evidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Evidence;

[Trait("Category", "Unit")]
public sealed class BulkEvidenceUploadServiceOutcomesTests
{
    [Theory]
    [InlineData("later.txt", "uploaded", "failed", 2, 1)]
    [InlineData("entry-b.txt", "partial", "notAttempted", 1, 0)]
    public async Task Upload_credits_zip_entries_only_to_their_input(
        string failedName, string archiveStatus, string laterStatus, int storedEntries, int completeInputs)
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);
        Mock<IActorContext> actor = new();
        actor.Setup(p => p.GetActor()).Returns("receipt-test");
        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = runId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId });

        Mock<IArtifactBlobStore> blobs = new();
        blobs.Setup(b => b.WriteAsync("artifacts", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://example.test/blob");
        Mock<IRunStoredEvidenceFileRepository> catalog = new();
        catalog.Setup(c => c.InsertAsync(It.IsAny<RunStoredEvidenceFileRecord>(), It.IsAny<CancellationToken>()))
            .Returns((RunStoredEvidenceFileRecord row, CancellationToken _) => row.OriginalFileName == failedName
                ? Task.FromException(new InvalidOperationException("Fixture storage failure."))
                : Task.CompletedTask);

        Mock<IZipEvidenceExpanderService> zip = new();
        zip.Setup(z => z.Expand(It.IsAny<Stream>(), "bundle.zip", It.IsAny<Guid?>()))
            .Returns(new ZipEvidenceExpansionResult
            {
                Files =
                [
                    new() { FileName = "entry-a.txt", Content = [1] },
                    new() { FileName = "entry-b.txt", Content = [2] },
                ],
            });

        BulkEvidenceUploadService service = new(
            scopeProvider.Object, actor.Object, Mock.Of<IAuditService>(), runs.Object,
            Mock.Of<IAgentTaskRepository>(), Mock.Of<IEvidenceBundleRepository>(), catalog.Object, blobs.Object, zip.Object,
            Mock.Of<IEvidenceAddedIncrementalReReviewCoordinator>(), Options.Create(new EvidenceBulkUploadOptions()),
            NullLogger<BulkEvidenceUploadService>.Instance);

        FormFileCollection files =
        [
            CreateFile("empty.txt", []),
            CreateFile("bundle.zip", [0x50, 0x4b, 0x03, 0x04]),
            CreateFile("later.txt", [1]),
            CreateFile("last.txt", [2]),
        ];

        BulkEvidenceUploadResult result = await service.UploadBulkEvidenceAsync(runId, files, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains($"{completeInputs} of 4 files were uploaded", result.FailureDetail);
        Assert.Equal(new[] { 0, 1, 2, 3 }, result.FileOutcomes.Select(row => row.FileIndex));
        Assert.Equal(new[] { "skipped", archiveStatus, laterStatus, "notAttempted" }, result.FileOutcomes.Select(row => row.Status));
        Assert.Equal(new[] { "entry-a.txt", "entry-b.txt" }.Take(storedEntries),
            result.FileOutcomes[1].EvidenceItems.Select(item => item.FileName));
        Assert.Equal(result.UploadedEvidenceItemIds, result.FileOutcomes[1].EvidenceItems.Select(item => item.EvidenceItemId));
        Assert.Empty(result.FileOutcomes[2].EvidenceItems);
        Assert.Empty(result.FileOutcomes[3].EvidenceItems);
        catalog.Verify(c => c.InsertAsync(
            It.Is<RunStoredEvidenceFileRecord>(row => row.OriginalFileName == "last.txt"),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static FormFile CreateFile(string name, byte[] content) =>
        new(new MemoryStream(content), 0, content.Length, "files", name) { Headers = new HeaderDictionary() };
}
