using System.Data;

using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Audit;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BaselineMutationAuditGovernedRunCompletedEchoWriterSameTxTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task WriteAsync_WhenSqlUnitOfWorkProvided_LogsCommitCompletedInsideTransaction()
    {
        string runId = Guid.NewGuid().ToString("N");
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IAuditService> auditService = new();
        Mock<IArchLucidUnitOfWork> uow = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        string details = BaselineMutationAuditGovernedRunCompletedEchoWriter.BuildAuthorityCommitCompletedDetails("v1", "Sys", 0);

        await BaselineMutationAuditGovernedRunCompletedEchoWriter.WriteAsync(
            "actor",
            runId,
            details,
            auditService.Object,
            scopeProvider.Object,
            NullLogger.Instance,
            uow.Object,
            CancellationToken.None);

        auditService.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.Run.CommitCompleted),
                uow.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WriteAsync_WhenNoUnitOfWork_UsesStandaloneLogAsync()
    {
        string runId = Guid.NewGuid().ToString("N");
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        string details = BaselineMutationAuditGovernedRunCompletedEchoWriter.BuildAuthorityCommitCompletedDetails("v1", "Sys", 2);

        await BaselineMutationAuditGovernedRunCompletedEchoWriter.WriteAsync(
            "actor",
            runId,
            details,
            auditService.Object,
            scopeProvider.Object,
            NullLogger.Instance,
            CancellationToken.None);

        auditService.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.Run.CommitCompleted),
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}