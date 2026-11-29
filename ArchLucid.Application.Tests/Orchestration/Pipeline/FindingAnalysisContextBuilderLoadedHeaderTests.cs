using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Orchestration.Pipeline;

[Trait("Category", "Unit")]
public sealed class FindingAnalysisContextBuilderLoadedHeaderTests
{
    [Fact]
    public async Task BuildForLoadedRunAsync_preserves_pin_checks_without_rereading_current_run()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        RunRecord run = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
        };
        ContextSnapshot snapshot = new() { SnapshotId = Guid.NewGuid(), RunId = run.RunId };
        CancellationToken ct = CancellationToken.None;
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IRunPolicyPackPinService> policy = new(MockBehavior.Strict);
        Mock<IRunEvidencePackagePinService> evidence = new(MockBehavior.Strict);
        ConflictException invalidEvidencePin = new("Evidence pin mismatch");
        policy.Setup(p => p.VerifyPinIntegrityOrThrowAsync(run, scope, ct)).Returns(Task.CompletedTask);
        evidence.Setup(e => e.VerifyPinIntegrityOrThrowAsync(run, scope, ct)).ThrowsAsync(invalidEvidencePin);
        FindingAnalysisContextBuilder builder = new(
            runs.Object, Mock.Of<IArchitectureVersionRepository>(), Mock.Of<IPolicyPackVersionRepository>(),
            evidence.Object, policy.Object);

        ConflictException rejection = await Assert.ThrowsAsync<ConflictException>(() =>
            builder.BuildForLoadedRunAsync(scope, run, snapshot, null, null, ct));

        Assert.Same(invalidEvidencePin, rejection);
        policy.Verify(p => p.VerifyPinIntegrityOrThrowAsync(run, scope, ct), Times.Once);
        evidence.Verify(e => e.VerifyPinIntegrityOrThrowAsync(run, scope, ct), Times.Once);
        runs.VerifyNoOtherCalls();

        run.ScopeProjectId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            builder.BuildForLoadedRunAsync(scope, run, snapshot, null, null, ct));
        policy.VerifyNoOtherCalls();
        evidence.VerifyNoOtherCalls();
        runs.VerifyNoOtherCalls();
    }
}
