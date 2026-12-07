using System.Data;

using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Feedback;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

/// <summary>TB-956: co-commit <see cref="AuditEventTypes.FindingFeedbackRecorded" /> with dbo.FindingFeedback insert when SQL UoW is available.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingFeedbackServiceSameTxAuditTests
{
    [Fact]
    public async Task RecordAsync_WhenSqlUnitOfWorkAvailable_CoCommitsFeedbackRowAndRequiredAudit()
    {
        (FindingFeedbackService sut, Mock<IFindingFeedbackRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut();

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<FindingFeedbackSubmission>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("insert"))
            .Returns(Task.CompletedTask);

        ScopeContext scope = CreateScope();
        FindingFeedbackSubmission submission = CreateSubmission(scope);

        await sut.RecordAsync(
            scope,
            "operator@test",
            submission,
            FindingClassification.ChecklistCoverage,
            CancellationToken.None);

        order.Should().Equal("insert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RecordAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (FindingFeedbackService sut, Mock<IFindingFeedbackRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<FindingFeedbackSubmission>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        ScopeContext scope = CreateScope();
        FindingFeedbackSubmission submission = CreateSubmission(scope);

        Func<Task> act = () => sut.RecordAsync(
            scope,
            "operator@test",
            submission,
            null,
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RecordAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesFeedbackRow()
    {
        Mock<IFindingFeedbackRepository> repository = new();
        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<FindingFeedbackSubmission>(),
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

        FindingFeedbackService sut = new(
            repository.Object,
            audit.Object,
            factory.Object,
            NullLogger<FindingFeedbackService>.Instance);

        ScopeContext scope = CreateScope();
        FindingFeedbackSubmission submission = CreateSubmission(scope);

        Func<Task> act = () => sut.RecordAsync(
            scope,
            "operator@test",
            submission,
            null,
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(
            r => r.InsertAsync(
                It.IsAny<FindingFeedbackSubmission>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    private static (
        FindingFeedbackService Sut,
        Mock<IFindingFeedbackRepository> Repository,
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

        Mock<IFindingFeedbackRepository> repository = new();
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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.FindingFeedbackRecorded),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        FindingFeedbackService sut = new(
            repository.Object,
            audit.Object,
            factory.Object,
            NullLogger<FindingFeedbackService>.Instance);

        return (sut, repository, unitOfWork, order);
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

    private static FindingFeedbackSubmission CreateSubmission(ScopeContext scope) =>
        new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = Guid.NewGuid(),
            FindingId = "finding-1",
            Score = 1,
        };
}