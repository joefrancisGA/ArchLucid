using System.Data;

using ArchLucid.Application.InfraEvidence.OperatorInferredConnections;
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
///     TB-956: co-commit OperatorInferredConnection confirm/dismiss with Required durable audit.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperatorInferredConnectionServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ConnectionId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task ConfirmAsync_WhenSqlUnitOfWorkAvailable_CoCommitsStatusUpdateAndRequiredAudit()
    {
        (OperatorInferredConnectionService sut,
            Mock<IOperatorInferredConnectionRepository> connections,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        connections
            .Setup(repository => repository.UpdateStatusInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperatorInferredConnectionMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mutate"))
            .Returns(Task.CompletedTask);

        OperatorInferredConnectionMutationResult result = await sut.ConfirmAsync(
            Scope,
            SnapshotId,
            new OperatorInferredConnectionConfirmRequest { ConnectionId = ConnectionId },
            "jwt:actor");

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("mutate", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DismissAsync_WhenSqlUnitOfWorkAvailable_CoCommitsStatusUpdateAndRequiredAudit()
    {
        (OperatorInferredConnectionService sut,
            Mock<IOperatorInferredConnectionRepository> connections,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut(auditEventType: AuditEventTypes.OperatorInferredConnectionDismissed);

        connections
            .Setup(repository => repository.UpdateStatusInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperatorInferredConnectionMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mutate"))
            .Returns(Task.CompletedTask);

        OperatorInferredConnectionMutationResult result = await sut.DismissAsync(
            Scope,
            SnapshotId,
            new OperatorInferredConnectionDismissRequest { ConnectionId = ConnectionId },
            "jwt:actor");

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("mutate", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (OperatorInferredConnectionService sut,
            Mock<IOperatorInferredConnectionRepository> connections,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        connections
            .Setup(repository => repository.UpdateStatusInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperatorInferredConnectionMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.ConfirmAsync(
            Scope,
            SnapshotId,
            new OperatorInferredConnectionConfirmRequest { ConnectionId = ConnectionId },
            "jwt:actor");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task DismissAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesMutationCommitted()
    {
        Mock<IOperatorInferredConnectionRepository> connections = CreateProposedConnectionMock();
        connections
            .Setup(repository => repository.UpdateStatusInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperatorInferredConnectionMutation>(),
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

        OperatorInferredConnectionService sut = new(
            connections.Object,
            Mock.Of<IAzureInventorySnapshotRepository>(),
            Mock.Of<IInferenceQuestionnaireItemGenerator>(),
            audit.Object,
            factory.Object,
            NullLogger<OperatorInferredConnectionService>.Instance);

        Func<Task> act = () => sut.DismissAsync(
            Scope,
            SnapshotId,
            new OperatorInferredConnectionDismissRequest { ConnectionId = ConnectionId },
            "jwt:actor");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        connections.Verify(
            repository => repository.UpdateStatusInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperatorInferredConnectionMutation>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    private static (
        OperatorInferredConnectionService Sut,
        Mock<IOperatorInferredConnectionRepository> Connections,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(bool failAudit = false, string auditEventType = AuditEventTypes.OperatorInferredConnectionConfirmed)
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

        Mock<IOperatorInferredConnectionRepository> connections = CreateProposedConnectionMock();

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
                    It.Is<AuditEvent>(e => e.EventType == auditEventType),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        OperatorInferredConnectionService sut = new(
            connections.Object,
            Mock.Of<IAzureInventorySnapshotRepository>(),
            Mock.Of<IInferenceQuestionnaireItemGenerator>(),
            audit.Object,
            factory.Object,
            NullLogger<OperatorInferredConnectionService>.Instance);

        return (sut, connections, unitOfWork, order);
    }

    private static Mock<IOperatorInferredConnectionRepository> CreateProposedConnectionMock()
    {
        Mock<IOperatorInferredConnectionRepository> connections = new();
        connections
            .Setup(repository => repository.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                ConnectionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperatorInferredConnectionRecord
            {
                ConnectionId = ConnectionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                SnapshotId = SnapshotId,
                Status = OperatorInferredConnectionStatus.Proposed,
                Source = OperatorInferredConnectionSource.Questionnaire,
                RuleName = "rule",
                QuestionText = "q",
                FromArmId = "/subscriptions/x/resourceGroups/rg/providers/Microsoft.Sql/servers/s",
                FromLabel = "s",
                ToHost = "db.example",
                CreatedUtc = DateTime.UtcNow.AddDays(-1),
                UpdatedUtc = DateTime.UtcNow.AddDays(-1),
            });

        return connections;
    }
}
