using System.Data;

using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>
///     INV-003 / TB-956: RiskExceptionExpired co-commits with enlisted MarkExpired when SQL UoW is available,
///     and still fail-closes on InMemory after the expire flip commits.
/// </summary>
[Trait("Category", "Unit")]
public sealed class RiskExceptionExpiredSameTxAuditTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task ListActiveAsync_WhenSqlUnitOfWorkAvailable_CoCommitsExpireAndRequiredAudit()
    {
        RiskExceptionRecord expired = CreateExpiredRecord(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));

        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        List<string> sequence = [];
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(
                TenantId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("mark-expired"))
            .ReturnsAsync([expired]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(TenantId, ProjectId, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("list-active"))
            .ReturnsAsync([]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RiskExceptionExpired),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit-expired"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = CreateSut(repository.Object, audit.Object, factory.Object);

        IReadOnlyList<RiskExceptionRecord> active =
            await sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        active.Should().BeEmpty();
        sequence.Should().Equal("mark-expired", "audit-expired", "commit", "list-active");
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        repository.Verify(
            r => r.MarkExpiredAsync(
                TenantId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object),
            Times.Once);
    }

    [Fact]
    public async Task ListActiveAsync_WhenSqlRequiredExpireAuditFails_RollsBackWithoutCommitOrList()
    {
        RiskExceptionRecord expired = CreateExpiredRecord(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));

        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(
                TenantId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .ReturnsAsync([expired]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(repository.Object, audit.Object, factory.Object);

        Func<Task> act = () => sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Be($"RiskExceptionExpired:{expired.RiskExceptionId:N}");

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(
            r => r.ListActiveForTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListActiveAsync_WhenInMemoryExpireAuditFailsAfterMark_ThrowsAndSkipsList()
    {
        RiskExceptionRecord expired = CreateExpiredRecord(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"));

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(repository.Object, audit.Object, factory.Object);

        Func<Task> act = () => sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Be($"RiskExceptionExpired:{expired.RiskExceptionId:N}");

        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(
            r => r.ListActiveForTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListActiveAsync_WhenInMemoryExpireAuditSucceeds_EmitsRequiredExpiredEventThenListsActive()
    {
        RiskExceptionRecord expired = CreateExpiredRecord(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        List<string> sequence = [];
        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("mark-expired"))
            .ReturnsAsync([expired]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(TenantId, ProjectId, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("list-active"))
            .ReturnsAsync([]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RiskExceptionExpired),
                It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit-expired"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = CreateSut(repository.Object, audit.Object, factory.Object);

        IReadOnlyList<RiskExceptionRecord> active =
            await sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        active.Should().BeEmpty();
        sequence.Should().Equal("mark-expired", "audit-expired", "list-active");
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.RiskExceptionExpired
                    && e.TenantId == TenantId
                    && e.WorkspaceId == WorkspaceId
                    && e.ProjectId == ProjectId
                    && e.ActorUserId == "system"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static RiskExceptionRecord CreateExpiredRecord(Guid riskExceptionId) =>
        new()
        {
            RiskExceptionId = riskExceptionId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            FindingId = "finding-expired",
            OwnerUserId = "owner",
            Rationale = "stale waiver",
            EvidenceRef = "artifact://evidence/1",
            Status = RiskExceptionStatus.Expired,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-30),
            CreatedByUserId = "creator",
        };

    private static RiskExceptionService CreateSut(
        IRiskExceptionRepository repository,
        IAuditService auditService,
        IArchLucidUnitOfWorkFactory factory) =>
        new(
            repository,
            Mock.Of<IFindingReviewTrailRepository>(),
            Mock.Of<IFindingInspectReadRepository>(),
            auditService,
            factory,
            NullLogger<RiskExceptionService>.Instance);
}
