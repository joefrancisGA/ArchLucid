using ArchLucid.Application.InfraEvidence.AuditEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Unit")]
public sealed class AuditEvidenceVerificationFailureReasonTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Repository_failure_is_reported_without_its_internal_diagnostic(bool scoped)
    {
        Guid tenantId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        ProjectScopeKey scope = ProjectScopeKey.Create(tenantId, Guid.NewGuid(), Guid.NewGuid());
        var repository = new Mock<IAuditEvidenceSnapshotRepository>(MockBehavior.Strict);
        const string internalDiagnostic = "Repository test diagnostic";
        repository.Setup(repo => repo.TryGetHeaderInScopeAsync(scope, snapshotId, CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException(internalDiagnostic));
        repository.Setup(repo => repo.TryGetHeaderAsync(tenantId, snapshotId, CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException(internalDiagnostic));
        AuditEvidenceSnapshotVerificationService service =
            new(repository.Object, NullLogger<AuditEvidenceSnapshotVerificationService>.Instance);

        AuditEvidenceSnapshotVerificationResult result = scoped
            ? await service.TryVerifyInScopeAsync(scope, snapshotId)
            : await service.TryVerifyAsync(tenantId, snapshotId);

        Assert.False(result.IsValid);
        Assert.Equal("Audit evidence snapshot could not be verified.", result.FailureReason);
    }
}
