using System.Data;

using ArchLucid.Application.InfraEvidence.SecureNowQuestionDispositions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
///     TB-956: co-commit SecureNow question disposition upserts with Required durable audit when SQL UoW is available.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SecureNowQuestionDispositionServiceSameTxAuditTests
{
    [Fact]
    public async Task ReopenAsync_WhenSqlUnitOfWorkAvailable_CoCommitsUpsertAndRequiredAudit()
    {
        (SecureNowQuestionDispositionService sut,
            Mock<ISecureNowQuestionDispositionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order,
            ScopeContext scope,
            Guid snapshotId,
            SecureNowQuestionDispositionRecord existing) = CreateSqlReopenSut();

        repository
            .Setup(r => r.TryUpsertAsync(
                It.IsAny<SecureNowQuestionDispositionRecord>(),
                existing.AuditEntries.Count,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("upsert"))
            .ReturnsAsync(true);

        SecureNowQuestionDispositionMutationResult result = await sut.ReopenAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionReopenRequest
            {
                SubscriptionId = existing.SubscriptionId,
                ResourceId = existing.ResourceId,
                QuestionKey = existing.QuestionKey,
                Reason = "Reopen for same-TX coverage.",
            },
            "operator@test");

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("upsert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReopenAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (SecureNowQuestionDispositionService sut,
            Mock<ISecureNowQuestionDispositionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _,
            ScopeContext scope,
            Guid snapshotId,
            SecureNowQuestionDispositionRecord existing) = CreateSqlReopenSut(failAudit: true);

        repository
            .Setup(r => r.TryUpsertAsync(
                It.IsAny<SecureNowQuestionDispositionRecord>(),
                existing.AuditEntries.Count,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(true);

        Func<Task> act = () => sut.ReopenAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionReopenRequest
            {
                SubscriptionId = existing.SubscriptionId,
                ResourceId = existing.ResourceId,
                QuestionKey = existing.QuestionKey,
                Reason = "Reopen for rollback coverage.",
            },
            "operator@test");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ReopenAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesDisposition()
    {
        ScopeContext scope = CreateScope();
        Guid snapshotId = Guid.NewGuid();
        SecureNowQuestionDispositionRecord existing = CreateExisting(scope, snapshotId);

        Mock<ISecureNowQuestionDispositionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdentityAsync(
                scope.TenantId,
                existing.SubscriptionId,
                existing.ResourceId,
                existing.QuestionKey,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository
            .Setup(r => r.TryUpsertAsync(
                It.IsAny<SecureNowQuestionDispositionRecord>(),
                existing.AuditEntries.Count,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots
            .Setup(s => s.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SubscriptionId = existing.SubscriptionId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
            });

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        SecureNowQuestionDispositionService sut = new(
            repository.Object,
            snapshots.Object,
            audit.Object,
            factory.Object,
            NullLogger<SecureNowQuestionDispositionService>.Instance);

        Func<Task> act = () => sut.ReopenAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionReopenRequest
            {
                SubscriptionId = existing.SubscriptionId,
                ResourceId = existing.ResourceId,
                QuestionKey = existing.QuestionKey,
                Reason = "InMemory post-commit audit failure.",
            },
            "operator@test");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(
            r => r.TryUpsertAsync(
                It.IsAny<SecureNowQuestionDispositionRecord>(),
                existing.AuditEntries.Count,
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    private static (
        SecureNowQuestionDispositionService Sut,
        Mock<ISecureNowQuestionDispositionRepository> Repository,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order,
        ScopeContext Scope,
        Guid SnapshotId,
        SecureNowQuestionDispositionRecord Existing) CreateSqlReopenSut(bool failAudit = false)
    {
        ScopeContext scope = CreateScope();
        Guid snapshotId = Guid.NewGuid();
        SecureNowQuestionDispositionRecord existing = CreateExisting(scope, snapshotId);

        IDbConnection connection = Mock.Of<IDbConnection>();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection);

        List<string> order = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<ISecureNowQuestionDispositionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdentityAsync(
                scope.TenantId,
                existing.SubscriptionId,
                existing.ResourceId,
                existing.QuestionKey,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots
            .Setup(s => s.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SubscriptionId = existing.SubscriptionId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
            });

        Mock<IAuditService> audit = new();

        if (failAudit)
        {
            audit
                .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit write failed"));
        }
        else
        {
            audit
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.SecureNowQuestionDispositionReopened),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        SecureNowQuestionDispositionService sut = new(
            repository.Object,
            snapshots.Object,
            audit.Object,
            factory.Object,
            NullLogger<SecureNowQuestionDispositionService>.Instance);

        return (sut, repository, unitOfWork, order, scope, snapshotId, existing);
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

    private static SecureNowQuestionDispositionRecord CreateExisting(ScopeContext scope, Guid snapshotId) =>
        new()
        {
            DispositionId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = snapshotId,
            SubscriptionId = "sub-1",
            ResourceId = "/subscriptions/sub-1/resource",
            QuestionKey = "unknown-evidence@v1",
            Source = SecureNowQuestionSource.InventoryEvidence,
            ScopeKind = SecureNowQuestionScopeKind.Resource,
            Status = SecureNowQuestionDispositionStatus.Answered,
            AnswerCode = "NamePeer",
            Reason = "Previous answer.",
            ExpirationUtc = DateTime.UtcNow.AddDays(30),
            EvidenceFingerprint = "fp-1",
            ActorKey = "prior-actor",
            UpdatedUtc = DateTime.UtcNow.AddHours(-1),
            AuditEntries =
            [
                new SecureNowQuestionDispositionAuditEntry
                {
                    Action = "Answered",
                    ActorKey = "prior-actor",
                    OccurredUtc = DateTime.UtcNow.AddHours(-1),
                    Reason = "Previous answer.",
                },
            ],
        };
}
