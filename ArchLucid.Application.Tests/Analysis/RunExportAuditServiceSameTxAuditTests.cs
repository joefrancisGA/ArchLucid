using System.Data;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Analysis;

/// <summary>TB-956: co-commit <see cref="AuditEventTypes.ArchitectureDocxExportGenerated" /> with RunExportRecords insert when SQL UoW is available.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunExportAuditServiceSameTxAuditTests
{
    private const string RunId = "deadbeefdeadbeefdeadbeefdeadbeef";

    [Fact]
    public async Task RecordAsync_WhenSqlUnitOfWorkAvailable_CoCommitsExportRowAndRequiredAudit()
    {
        (RunExportAuditService sut, Mock<IRunExportRecordRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut();

        repository
            .Setup(r => r.CreateAsync(
                It.IsAny<RunExportRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("create"))
            .Returns(Task.CompletedTask);

        await sut.RecordAsync(
            RunId,
            "analysis-report-consulting-docx",
            "docx",
            "file.docx",
            null,
            null,
            false,
            null,
            null,
            emitArchitectureDocxExportGeneratedAudit: true,
            cancellationToken: CancellationToken.None);

        order.Should().Equal("create", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RecordAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (RunExportAuditService sut, Mock<IRunExportRecordRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.CreateAsync(
                It.IsAny<RunExportRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RecordAsync(
            RunId,
            "analysis-report-consulting-docx",
            "docx",
            "file.docx",
            null,
            null,
            false,
            null,
            null,
            emitArchitectureDocxExportGeneratedAudit: true,
            cancellationToken: CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RecordAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesExportRow()
    {
        Mock<IRunExportRecordRepository> repository = new();
        repository
            .Setup(r => r.CreateAsync(
                It.IsAny<RunExportRecord>(),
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

        RunExportAuditService sut = new(
            repository.Object,
            audit.Object,
            factory.Object,
            NullLogger<RunExportAuditService>.Instance);

        Func<Task> act = () => sut.RecordAsync(
            RunId,
            "analysis-report-consulting-docx",
            "docx",
            "file.docx",
            null,
            null,
            false,
            null,
            null,
            emitArchitectureDocxExportGeneratedAudit: true,
            cancellationToken: CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(
            r => r.CreateAsync(
                It.IsAny<RunExportRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    [Fact]
    public async Task RecordAsync_WhenEmitAuditFalse_DoesNotOpenUnitOfWorkOrAudit()
    {
        Mock<IRunExportRecordRepository> repository = new();
        repository
            .Setup(r => r.CreateAsync(It.IsAny<RunExportRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        Mock<IAuditService> audit = new();

        RunExportAuditService sut = new(
            repository.Object,
            audit.Object,
            factory.Object,
            NullLogger<RunExportAuditService>.Instance);

        await sut.RecordAsync(
            RunId,
            "analysis-report-consulting-docx",
            "docx",
            "file.docx",
            null,
            null,
            false,
            null,
            null,
            emitArchitectureDocxExportGeneratedAudit: false,
            cancellationToken: CancellationToken.None);

        factory.Verify(f => f.CreateAsync(It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (
        RunExportAuditService Sut,
        Mock<IRunExportRecordRepository> Repository,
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

        Mock<IRunExportRecordRepository> repository = new();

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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ArchitectureDocxExportGenerated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        RunExportAuditService sut = new(
            repository.Object,
            audit.Object,
            factory.Object,
            NullLogger<RunExportAuditService>.Instance);

        return (sut, repository, unitOfWork, order);
    }
}