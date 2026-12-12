using System.Data;

using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>TB-956 wave 2: risk-waiver create/revoke/renew co-commit Required audit when SQL UoW is available.</summary>
[Trait("Category", "Unit")]
public sealed class RiskExceptionServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task CreateAsync_WhenSqlUnitOfWorkAvailable_CoCommitsMutationAndRequiredAudit()
    {
        const string findingId = "finding-create-same-tx";
        (Mock<IRiskExceptionRepository> repository, Mock<IFindingReviewTrailRepository> trail) =
            CreateAllowedFindingMocks(findingId);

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

        repository
            .Setup(r => r.CreateAsync(
                It.IsAny<RiskExceptionRecord>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("create"))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = CreateSut(repository.Object, trail.Object, auditService.Object, factory.Object);

        RiskExceptionRecord result = await sut.CreateAsync(
            new CreateRiskExceptionRequest
            {
                FindingId = findingId,
                RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                OwnerUserId = "owner@contoso.com",
                Rationale = "temporary accept while compensating control lands",
                EvidenceRef = "artifact://evidence/1",
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(30),
            },
            Scope,
            "operator-1",
            CancellationToken.None);

        result.FindingId.Should().Be(findingId);
        sequence.Should().Equal("commit", "create", "audit", "commit");
        auditService.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RiskExceptionCreated),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        const string findingId = "finding-create-rollback";
        (Mock<IRiskExceptionRepository> repository, Mock<IFindingReviewTrailRepository> trail) =
            CreateAllowedFindingMocks(findingId);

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

        repository
            .Setup(r => r.CreateAsync(
                It.IsAny<RiskExceptionRecord>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(repository.Object, trail.Object, auditService.Object, factory.Object);

        Func<Task> act = () => sut.CreateAsync(
            new CreateRiskExceptionRequest
            {
                FindingId = findingId,
                RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                OwnerUserId = "owner@contoso.com",
                Rationale = "temporary accept while compensating control lands",
                EvidenceRef = "artifact://evidence/1",
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(30),
            },
            Scope,
            "operator-1",
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().StartWith("RiskExceptionCreated:");

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_WhenSqlUnitOfWorkAvailable_CoCommitsMutationAndRequiredAudit()
    {
        Guid exceptionId = Guid.NewGuid();
        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.GetByIdAsync(Scope.TenantId, exceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RiskExceptionRecord
            {
                RiskExceptionId = exceptionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                FindingId = "finding-revoke",
                Status = RiskExceptionStatus.Active,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
                CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
                CreatedByUserId = "creator",
                OwnerUserId = "owner",
                Rationale = "accepted",
                EvidenceRef = "artifact://evidence/1",
            });
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        repository
            .Setup(r => r.RevokeAsync(
                Scope.TenantId,
                exceptionId,
                "operator-1",
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("revoke"))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = CreateSut(
            repository.Object,
            Mock.Of<IFindingReviewTrailRepository>(),
            auditService.Object,
            factory.Object);

        await sut.RevokeAsync(Scope.TenantId, exceptionId, "operator-1", CancellationToken.None);

        sequence.Should().Equal("commit", "revoke", "audit", "commit");
    }

    [Fact]
    public async Task RevokeAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid exceptionId = Guid.NewGuid();
        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.GetByIdAsync(Scope.TenantId, exceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RiskExceptionRecord
            {
                RiskExceptionId = exceptionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                FindingId = "finding-revoke-rollback",
                Status = RiskExceptionStatus.Active,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
                CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
                CreatedByUserId = "creator",
                OwnerUserId = "owner",
                Rationale = "accepted",
                EvidenceRef = "artifact://evidence/1",
            });
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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

        repository
            .Setup(r => r.RevokeAsync(
                Scope.TenantId,
                exceptionId,
                "operator-1",
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(
            repository.Object,
            Mock.Of<IFindingReviewTrailRepository>(),
            auditService.Object,
            factory.Object);

        Func<Task> act = () => sut.RevokeAsync(Scope.TenantId, exceptionId, "operator-1", CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().StartWith("RiskExceptionRevoked:");

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RenewAsync_WhenSqlUnitOfWorkAvailable_CoCommitsMutationAndRequiredAudit()
    {
        Guid exceptionId = Guid.NewGuid();
        DateTimeOffset renewedExpiry = DateTimeOffset.UtcNow.AddDays(45);
        RiskExceptionRecord existing = new()
        {
            RiskExceptionId = exceptionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FindingId = "finding-renew-sql",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedByUserId = "creator",
            OwnerUserId = "owner",
            Rationale = "accepted",
            EvidenceRef = "artifact://evidence/1",
        };

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.GetByIdAsync(Scope.TenantId, exceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(Scope.TenantId, Scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        Mock<IFindingReviewTrailRepository> trail = new();
        trail
            .Setup(repo => repo.ListByFindingAsync(Scope.TenantId, existing.FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new FindingReviewEventRecord
                {
                    EventId = Guid.NewGuid(),
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId,
                    FindingId = existing.FindingId,
                    ReviewerUserId = "reviewer",
                    Action = FindingReviewAction.RecordDisposition,
                    Disposition = Disposition.Accepted,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                },
            ]);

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

        repository
            .Setup(r => r.MarkExpiredAsync(
                Scope.TenantId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .ReturnsAsync([]);

        repository
            .Setup(r => r.RenewAsync(
                Scope.TenantId,
                exceptionId,
                renewedExpiry,
                "operator-1",
                null,
                null,
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("renew"))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = CreateSut(repository.Object, trail.Object, auditService.Object, factory.Object);

        await sut.RenewAsync(
            Scope.TenantId,
            exceptionId,
            new RenewRiskExceptionRequest { ExpiresAtUtc = renewedExpiry },
            "operator-1",
            CancellationToken.None);

        sequence.Should().Equal("commit", "renew", "audit", "commit");
    }

    [Fact]
    public async Task RenewAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid exceptionId = Guid.NewGuid();
        DateTimeOffset renewedExpiry = DateTimeOffset.UtcNow.AddDays(45);
        RiskExceptionRecord existing = new()
        {
            RiskExceptionId = exceptionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FindingId = "finding-renew-rollback",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedByUserId = "creator",
            OwnerUserId = "owner",
            Rationale = "accepted",
            EvidenceRef = "artifact://evidence/1",
        };

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.GetByIdAsync(Scope.TenantId, exceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(Scope.TenantId, Scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        Mock<IFindingReviewTrailRepository> trail = new();
        trail
            .Setup(repo => repo.ListByFindingAsync(Scope.TenantId, existing.FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new FindingReviewEventRecord
                {
                    EventId = Guid.NewGuid(),
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId,
                    FindingId = existing.FindingId,
                    ReviewerUserId = "reviewer",
                    Action = FindingReviewAction.RecordDisposition,
                    Disposition = Disposition.Accepted,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                },
            ]);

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

        repository
            .Setup(r => r.RenewAsync(
                Scope.TenantId,
                exceptionId,
                renewedExpiry,
                "operator-1",
                null,
                null,
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(repository.Object, trail.Object, auditService.Object, factory.Object);

        Func<Task> act = () => sut.RenewAsync(
            Scope.TenantId,
            exceptionId,
            new RenewRiskExceptionRequest { ExpiresAtUtc = renewedExpiry },
            "operator-1",
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().StartWith("RiskExceptionRenewed:");

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RenewAsync_WhenInMemoryDurableAuditFailsAfterWrite_ThrowsDurableAuditWriteFailedException()
    {
        Guid exceptionId = Guid.NewGuid();
        DateTimeOffset renewedExpiry = DateTimeOffset.UtcNow.AddDays(45);
        RiskExceptionRecord existing = new()
        {
            RiskExceptionId = exceptionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FindingId = "finding-renew",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedByUserId = "creator",
            OwnerUserId = "owner",
            Rationale = "accepted",
            EvidenceRef = "artifact://evidence/1",
        };

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.GetByIdAsync(Scope.TenantId, exceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(Scope.TenantId, Scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);
        repository
            .Setup(r => r.RenewAsync(
                Scope.TenantId,
                exceptionId,
                renewedExpiry,
                "operator-1",
                null,
                null,
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()))
            .Returns(Task.CompletedTask);

        Mock<IFindingReviewTrailRepository> trail = new();
        trail
            .Setup(repo => repo.ListByFindingAsync(Scope.TenantId, existing.FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new FindingReviewEventRecord
                {
                    EventId = Guid.NewGuid(),
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId,
                    FindingId = existing.FindingId,
                    ReviewerUserId = "reviewer",
                    Action = FindingReviewAction.RecordDisposition,
                    Disposition = Disposition.Accepted,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                },
            ]);

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = CreateSut(repository.Object, trail.Object, auditService.Object, factory.Object);

        Func<Task> act = () => sut.RenewAsync(
            Scope.TenantId,
            exceptionId,
            new RenewRiskExceptionRequest { ExpiresAtUtc = renewedExpiry },
            "operator-1",
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().StartWith("RiskExceptionRenewed:");

        unitOfWork.Verify(
            u => u.CommitAsync(It.IsAny<CancellationToken>()),
            Times.AtLeastOnce(),
            "expired-mark housekeeping commits before renewal audit failure");
    }

    private static (Mock<IRiskExceptionRepository> Repository, Mock<IFindingReviewTrailRepository> Trail)
        CreateAllowedFindingMocks(string findingId)
    {
        Mock<IFindingReviewTrailRepository> trail = new();
        trail
            .Setup(repo => repo.ListByFindingAsync(Scope.TenantId, findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new FindingReviewEventRecord
                {
                    EventId = Guid.NewGuid(),
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId,
                    FindingId = findingId,
                    ReviewerUserId = "reviewer",
                    Action = FindingReviewAction.RecordDisposition,
                    Disposition = Disposition.Accepted,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                },
            ]);

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(Scope.TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repository
            .Setup(r => r.MarkExpiredAsync(
                Scope.TenantId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>()))
            .ReturnsAsync([]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(Scope.TenantId, Scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return (repository, trail);
    }

    private static RiskExceptionService CreateSut(
        IRiskExceptionRepository repository,
        IFindingReviewTrailRepository trail,
        IAuditService auditService,
        IArchLucidUnitOfWorkFactory factory)
    {
        return new RiskExceptionService(
            repository,
            trail,
            Mock.Of<IFindingInspectReadRepository>(),
            auditService,
            factory,
            NullLogger<RiskExceptionService>.Instance);
    }
}
