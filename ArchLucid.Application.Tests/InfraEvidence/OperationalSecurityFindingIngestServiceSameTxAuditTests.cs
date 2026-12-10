using System.Data;

using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.TestSupport.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>TB-956: co-commit operational finding ingest mutates with Required durable audit.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalSecurityFindingIngestServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task IngestBatchAsync_WhenSqlUnitOfWorkAvailable_CoCommitsInsertAndRequiredAudit()
    {
        (OperationalSecurityFindingIngestService sut,
            Mock<IOperationalSecurityFindingRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        repository
            .Setup(r => r.TryGetByNaturalKeyInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<CloudProvider>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((OperationalSecurityFindingRecord?)null);

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<IReadOnlyList<OperationalSecurityFindingMetadataRecord>>(),
                It.IsAny<OperationalSecurityFindingObservationRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("insert"))
            .Returns(Task.CompletedTask);

        OperationalSecurityFindingBatchIngestResult result = await sut.IngestBatchAsync(
            Scope,
            [CreateValidIngestItem()],
            "actor@test",
            CancellationToken.None);

        result.IngestedCount.Should().Be(1);
        order.Should().Equal("insert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task IngestBatchAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (OperationalSecurityFindingIngestService sut,
            Mock<IOperationalSecurityFindingRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.TryGetByNaturalKeyInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<CloudProvider>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((OperationalSecurityFindingRecord?)null);

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<IReadOnlyList<OperationalSecurityFindingMetadataRecord>>(),
                It.IsAny<OperationalSecurityFindingObservationRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        OperationalSecurityFindingBatchIngestResult result = await sut.IngestBatchAsync(
            Scope,
            [CreateValidIngestItem()],
            "actor@test",
            CancellationToken.None);

        result.FailedCount.Should().Be(1);
        result.Items[0].Succeeded.Should().BeFalse();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (
        OperationalSecurityFindingIngestService Sut,
        Mock<IOperationalSecurityFindingRepository> Repository,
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

        Mock<IOperationalSecurityFindingRepository> repository = new();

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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.OperationalSecurityFindingIngested),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);

            audit
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.OperationalSecurityFindingDeduplicated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        OperationalSecurityFindingIngestService sut = new(
            repository.Object,
            OperationalSecurityFindingIngestTestFactory.EmptyPathRepository(),
            ArchLucid.TestSupport.InfraEvidence.SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            audit.Object,
            factory.Object,
            NullLogger<OperationalSecurityFindingIngestService>.Instance);

        return (sut, repository, unitOfWork, order);
    }

    private static OperationalSecurityFindingIngestItem CreateValidIngestItem() =>
        new()
        {
            Provider = CloudProvider.Azure,
            SourceSystem = "unit-test",
            SourceFindingId = "finding-001",
            Title = "Test finding",
            Status = OperationalSecurityFindingStatus.Open,
        };
}