using System.Data;

using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class GovernanceMutationAuditScopeTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Revoke_audit_preserves_persisted_waiver_scope(bool hasRun)
    {
        Guid waiverId = Guid.NewGuid();
        Guid? runId = hasRun ? Guid.NewGuid() : null;
        RiskExceptionRecord record = new()
        {
            RiskExceptionId = waiverId,
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = runId,
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(1),
        };
        Mock<IRiskExceptionRepository> repository = new();
        repository.Setup(r => r.GetByIdAsync(record.TenantId, waiverId, CancellationToken.None))
            .ReturnsAsync(record);
        repository.Setup(r => r.MarkExpiredAsync(record.TenantId, It.IsAny<DateTimeOffset>(), CancellationToken.None))
            .ReturnsAsync(Array.Empty<RiskExceptionRecord>());
        List<AuditEvent> events = [];
        RiskExceptionService service = new(
            repository.Object,
            Mock.Of<IFindingReviewTrailRepository>(),
            Mock.Of<IFindingInspectReadRepository>(),
            CaptureAudit(events),
            CreateInMemoryUnitOfWorkFactory(),
            NullLogger<RiskExceptionService>.Instance);

        await service.RevokeAsync(record.TenantId, waiverId, "operator", CancellationToken.None);

        AuditEvent item = Assert.Single(events);
        Assert.Equal(AuditEventTypes.RiskExceptionRevoked, item.EventType);
        Assert.Equal(record.TenantId, item.TenantId);
        Assert.Equal(record.WorkspaceId, item.WorkspaceId);
        Assert.Equal(record.ProjectId, item.ProjectId);
        Assert.Equal(runId, item.RunId);
        repository.Verify(r => r.RevokeAsync(record.TenantId, waiverId, "operator",
            It.IsAny<DateTimeOffset>(), CancellationToken.None, It.IsAny<IDbConnection?>(),
            It.IsAny<IDbTransaction?>()), Times.Once);
    }

    [Fact]
    public async Task Record_run_disposition_audit_preserves_the_validated_scope()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IRunRepository> repository = new();
        repository.Setup(r => r.GetByIdAsync(scope, runId, CancellationToken.None)).ReturnsAsync(new RunRecord());
        repository.Setup(r => r.TrySetOperatorGovernanceDispositionAsync(scope, runId,
                nameof(RunOperatorGovernanceDecision.Approved), null, "operator", It.IsAny<DateTime>(), CancellationToken.None))
            .ReturnsAsync(true);
        List<AuditEvent> events = [];
        RunOperatorGovernanceDispositionService service = new(repository.Object, CaptureAudit(events),
            PolicyPackGovernanceDryRunSealedManifestTestSupport.CreateAuthorityQueryServiceForAnyRun(scope),
            PolicyPackGovernanceDryRunSealedManifestTestSupport.CreateManifestHashService(),
            ArchLucid.TestSupport.ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory(),
            NullLogger<RunOperatorGovernanceDispositionService>.Instance);

        await service.RecordAsync(runId, new RecordRunOperatorGovernanceDispositionRequest
        {
            Decision = RunOperatorGovernanceDecision.Approved,
        }, scope, "operator", false, CancellationToken.None);

        AuditEvent item = Assert.Single(events);
        Assert.Equal(AuditEventTypes.RunOperatorGovernanceDispositionRecorded, item.EventType);
        Assert.Equal(scope.TenantId, item.TenantId);
        Assert.Equal(scope.WorkspaceId, item.WorkspaceId);
        Assert.Equal(scope.ProjectId, item.ProjectId);
        Assert.Equal<Guid?>(runId, item.RunId);
        Assert.True(item.ExplicitActor);
        Assert.Equal("operator", item.ActorUserId);
    }

    private static IAuditService CaptureAudit(List<AuditEvent> events)
    {
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, CancellationToken>((item, _) => events.Add(item))
            .Returns(Task.CompletedTask);
        return audit.Object;
    }

    private static IArchLucidUnitOfWorkFactory CreateInMemoryUnitOfWorkFactory()
    {
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);
        return factory.Object;
    }
}
