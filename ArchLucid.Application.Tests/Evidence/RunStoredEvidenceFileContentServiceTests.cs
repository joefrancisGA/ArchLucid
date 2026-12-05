using ArchLucid.Application.Common;
using ArchLucid.Application.Evidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Evidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Evidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunStoredEvidenceFileContentServiceTests
{
    [Theory]
    [InlineData("denied-run")]
    [InlineData("unbound-run")]
    [InlineData("unbound-file")]
    [InlineData("allowed")]
    public async Task Only_exact_scoped_evidence_reaches_the_blob_read_and_audit(string scenario)
    {
        const string itemId = "contract";
        const string blob = "fixtures/stored-evidence";
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        var actor = new Mock<IActorContext>(MockBehavior.Strict);
        var runs = new Mock<IRunRepository>(MockBehavior.Strict);
        var files = new Mock<IRunStoredEvidenceFileRepository>(MockBehavior.Strict);
        var blobs = new Mock<IArtifactBlobStore>(MockBehavior.Strict);
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        scopes.Setup(s => s.GetCurrentScope()).Returns(scope);
        runs.Setup(r => r.GetByIdAsync(scope, runId, CancellationToken.None)).ReturnsAsync(scenario == "denied-run" ? null :
            new RunRecord { RunId = runId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scenario == "unbound-run" ? Guid.NewGuid() : scope.ProjectId });
        if (scenario is "unbound-file" or "allowed")
            files.Setup(f => f.TryGetByEvidenceItemIdAsync(scope, runId, itemId, CancellationToken.None))
                .ReturnsAsync(new RunStoredEvidenceFileRecord { EvidenceItemId = itemId, RunId = runId,
                    TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                    ScopeProjectId = scenario == "unbound-file" ? Guid.NewGuid() : scope.ProjectId,
                    BlobUri = blob, OriginalFileName = "fixture.txt", ContentType = "text/plain" });

        if (scenario == "allowed")
        {
            actor.Setup(a => a.GetActor()).Returns("fixture-reader");
            blobs.Setup(b => b.ReadAsync(blob, CancellationToken.None)).ReturnsAsync("AQID");
            audit.Setup(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.EvidenceSourceOpened &&
                e.TenantId == scope.TenantId && e.WorkspaceId == scope.WorkspaceId && e.ProjectId == scope.ProjectId &&
                e.RunId == runId), CancellationToken.None)).Returns(Task.CompletedTask);
        }

        var service = new RunStoredEvidenceFileContentService(scopes.Object, actor.Object, runs.Object, files.Object,
            blobs.Object, audit.Object, NullLogger<RunStoredEvidenceFileContentService>.Instance);
        var result = await service.GetContentAsync(runId, itemId, CancellationToken.None);
        if (scenario == "allowed")
        {
            Assert.NotNull(result);
            Assert.Equal(new byte[] { 1, 2, 3 }, result.Bytes);
            Assert.Equal("fixture.txt", result.OriginalFileName);
        }
        else
        {
            Assert.Null(result);
            blobs.VerifyNoOtherCalls();
            audit.VerifyNoOtherCalls();
        }

        runs.VerifyAll();
        files.VerifyAll();
        blobs.VerifyAll();
        audit.VerifyAll();
    }
}
