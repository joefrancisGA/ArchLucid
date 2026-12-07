using System.Data;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Conversation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Host.Core.Services.Ask;
using ArchLucid.Persistence.Conversation;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Host.Core.Tests.Ask;

/// <summary>TB-956: co-commit <see cref="AuditEventTypes.FindingAskConversationPersisted" /> with Ask assistant SQL persist when UoW is available.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingAskConversationPersistServiceSameTxAuditTests
{
    [Fact]
    public async Task PersistAssistantTurn_WhenSqlUnitOfWorkAvailable_CoCommitsMessageRowAndRequiredAudit()
    {
        (FindingAskConversationPersistService sut, Mock<IConversationMessageRepository> messages, Mock<IConversationThreadRepository> threads, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut();

        messages
            .Setup(m => m.AddAsync(
                It.IsAny<ConversationMessage>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("message"))
            .Returns(Task.CompletedTask);

        threads
            .Setup(t => t.UpdateLastUpdatedAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("thread"))
            .Returns(Task.CompletedTask);

        ScopeContext scope = CreateScope();
        Guid threadId = Guid.NewGuid();

        await sut.PersistAssistantTurnWithRequiredAuditAsync(
            scope,
            "operator@test",
            "finding-1",
            Guid.NewGuid(),
            threadId,
            "answer body",
            """{"referencedDecisions":[]}""",
            CancellationToken.None);

        order.Should().Equal("message", "thread", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PersistAssistantTurn_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (FindingAskConversationPersistService sut, Mock<IConversationMessageRepository> messages, Mock<IConversationThreadRepository> threads, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        messages
            .Setup(m => m.AddAsync(
                It.IsAny<ConversationMessage>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        threads
            .Setup(t => t.UpdateLastUpdatedAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        ScopeContext scope = CreateScope();

        Func<Task> act = () => sut.PersistAssistantTurnWithRequiredAuditAsync(
            scope,
            "operator@test",
            "finding-1",
            Guid.NewGuid(),
            Guid.NewGuid(),
            "answer",
            "{}",
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task PersistAssistantTurn_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesMessageRow()
    {
        Mock<IConversationMessageRepository> messages = new();
        messages
            .Setup(m => m.AddAsync(
                It.IsAny<ConversationMessage>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

        Mock<IConversationThreadRepository> threads = new();
        threads
            .Setup(t => t.UpdateLastUpdatedAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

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

        FindingAskConversationPersistService sut = new(
            messages.Object,
            threads.Object,
            audit.Object,
            factory.Object,
            NullLogger<FindingAskConversationPersistService>.Instance);

        ScopeContext scope = CreateScope();

        Func<Task> act = () => sut.PersistAssistantTurnWithRequiredAuditAsync(
            scope,
            "operator@test",
            "finding-1",
            Guid.NewGuid(),
            Guid.NewGuid(),
            "answer",
            "{}",
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        messages.Verify(
            m => m.AddAsync(It.IsAny<ConversationMessage>(), It.IsAny<CancellationToken>(), null, null),
            Times.Once);
    }

    private static (
        FindingAskConversationPersistService Sut,
        Mock<IConversationMessageRepository> Messages,
        Mock<IConversationThreadRepository> Threads,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(bool failAudit = false)
    {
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

        Mock<IConversationMessageRepository> messages = new();
        Mock<IConversationThreadRepository> threads = new();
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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.FindingAskConversationPersisted),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        FindingAskConversationPersistService sut = new(
            messages.Object,
            threads.Object,
            audit.Object,
            factory.Object,
            NullLogger<FindingAskConversationPersistService>.Instance);

        return (sut, messages, threads, unitOfWork, order);
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
}