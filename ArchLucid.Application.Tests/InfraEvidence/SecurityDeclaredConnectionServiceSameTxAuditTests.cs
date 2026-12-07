using System.Data;

using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.InfraEvidence.SecurityDeclaredConnections;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>TB-956: co-commit SecurityDeclaredConnection mutates with Required durable audit.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityDeclaredConnectionServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid FromCloudResourceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ToCloudResourceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task CreateAsync_WhenSqlUnitOfWorkAvailable_CoCommitsInsertAndRequiredAudit()
    {
        (SecurityDeclaredConnectionService sut,
            Mock<ISecurityDeclaredConnectionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        repository
            .Setup(r => r.TryInsertActiveAsync(
                It.IsAny<SecurityDeclaredConnectionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("insert"))
            .ReturnsAsync(true);

        SecurityDeclaredConnectionCreateResult result = await sut.CreateAsync(
            Scope,
            CreateValidCreateRequest());

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("insert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (SecurityDeclaredConnectionService sut,
            Mock<ISecurityDeclaredConnectionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.TryInsertActiveAsync(
                It.IsAny<SecurityDeclaredConnectionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(true);

        Func<Task> act = () => sut.CreateAsync(Scope, CreateValidCreateRequest());

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RenewAsync_WhenSqlUnitOfWorkAvailable_CoCommitsMutationAndRequiredAudit()
    {
        Guid connectionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        DateTime utcNow = DateTime.UtcNow;
        SecurityDeclaredConnectionRenewRequest renewRequest = new()
        {
            ExpirationUtc = utcNow.AddDays(60),
            RenewedByActorKey = "renewer@test",
            ApprovedByActorKey = "approver@test",
        };

        Mock<ISecurityDeclaredConnectionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                connectionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDeclaredConnectionRecord
            {
                ConnectionId = connectionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                FromCloudResourceId = FromCloudResourceId,
                ToCloudResourceId = ToCloudResourceId,
                RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
                Rationale = "rationale",
                ExpirationUtc = utcNow.AddDays(10),
                Status = SecurityDeclaredConnectionStatus.Active,
                RequestedByActorKey = "req",
                ApprovedByActorKey = "app",
                PayloadHashSha256 = [1],
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            });

        (SecurityDeclaredConnectionService sut, Mock<ISecurityDeclaredConnectionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut(repository: repository);

        repo
            .Setup(r => r.UpdateRenewalInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityDeclaredConnectionRenewalMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("renew"))
            .Returns(Task.CompletedTask);

        SecurityDeclaredConnectionRenewResult result = await sut.RenewAsync(Scope, connectionId, renewRequest);

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("renew", "audit", "commit");
    }

    [Fact]
    public async Task RenewAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid connectionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        DateTime utcNow = DateTime.UtcNow;

        Mock<ISecurityDeclaredConnectionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                connectionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDeclaredConnectionRecord
            {
                ConnectionId = connectionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                FromCloudResourceId = FromCloudResourceId,
                ToCloudResourceId = ToCloudResourceId,
                RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
                Rationale = "rationale",
                ExpirationUtc = utcNow.AddDays(10),
                Status = SecurityDeclaredConnectionStatus.Active,
                RequestedByActorKey = "req",
                ApprovedByActorKey = "app",
                PayloadHashSha256 = [1],
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            });

        (SecurityDeclaredConnectionService sut, Mock<ISecurityDeclaredConnectionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true);

        repo
            .Setup(r => r.UpdateRenewalInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityDeclaredConnectionRenewalMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RenewAsync(
            Scope,
            connectionId,
            new SecurityDeclaredConnectionRenewRequest
            {
                ExpirationUtc = utcNow.AddDays(60),
                RenewedByActorKey = "renewer@test",
                ApprovedByActorKey = "approver@test",
            });

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SweepExpiredAsync_WhenSqlUnitOfWorkAvailable_CoCommitsExpiryProcessedAndRequiredAudit()
    {
        Guid connectionId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        DateTime utcNow = DateTime.UtcNow;
        SecurityDeclaredConnectionRecord expired = new()
        {
            ConnectionId = connectionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FromCloudResourceId = FromCloudResourceId,
            ToCloudResourceId = ToCloudResourceId,
            RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
            Rationale = "rationale",
            ExpirationUtc = utcNow.AddMinutes(-10),
            Status = SecurityDeclaredConnectionStatus.Expired,
            RequestedByActorKey = "req",
            ApprovedByActorKey = "app",
            PayloadHashSha256 = [1],
            CreatedUtc = utcNow.AddDays(-2),
            UpdatedUtc = utcNow,
        };

        Mock<ISecurityDeclaredConnectionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        (SecurityDeclaredConnectionService sut, Mock<ISecurityDeclaredConnectionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut(repository: repository);

        repo
            .Setup(r => r.MarkExpiryProcessedInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityDeclaredConnectionExpiryProcessedMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mark"))
            .ReturnsAsync(true);

        SecurityDeclaredConnectionExpirySweepResult result = await sut.SweepExpiredAsync(Scope);

        result.ExpiredCount.Should().Be(1);
        order.Should().Equal("mark", "audit", "commit");
    }

    [Fact]
    public async Task SweepExpiredAsync_WhenExpiryAlreadyProcessed_SkipsAuditWithoutCommit()
    {
        Guid connectionId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        DateTime utcNow = DateTime.UtcNow;
        SecurityDeclaredConnectionRecord expired = new()
        {
            ConnectionId = connectionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FromCloudResourceId = FromCloudResourceId,
            ToCloudResourceId = ToCloudResourceId,
            RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
            Rationale = "rationale",
            ExpirationUtc = utcNow.AddMinutes(-10),
            Status = SecurityDeclaredConnectionStatus.Expired,
            RequestedByActorKey = "req",
            ApprovedByActorKey = "app",
            PayloadHashSha256 = [1],
            CreatedUtc = utcNow.AddDays(-2),
            UpdatedUtc = utcNow,
        };

        Mock<ISecurityDeclaredConnectionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        Mock<IAuditService> audit = new();
        (SecurityDeclaredConnectionService sut, Mock<ISecurityDeclaredConnectionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, audit: audit);

        repo
            .Setup(r => r.MarkExpiryProcessedInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityDeclaredConnectionExpiryProcessedMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(false);

        await sut.SweepExpiredAsync(Scope);

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.SecurityDeclaredConnectionExpired),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()),
            Times.Never);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Mock<ISecurityDeclaredConnectionRepository> repository = new();
        Guid connectionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        DateTime utcNow = DateTime.UtcNow;

        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                connectionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDeclaredConnectionRecord
            {
                ConnectionId = connectionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                FromCloudResourceId = FromCloudResourceId,
                ToCloudResourceId = ToCloudResourceId,
                RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
                Rationale = "rationale",
                ExpirationUtc = utcNow.AddDays(30),
                Status = SecurityDeclaredConnectionStatus.Active,
                RequestedByActorKey = "req",
                ApprovedByActorKey = "app",
                PayloadHashSha256 = [1],
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            });

        (SecurityDeclaredConnectionService sut, _, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true);

        repository
            .Setup(r => r.RevokeInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityDeclaredConnectionRevokeMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RevokeAsync(Scope, connectionId, "revoker@test");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    private static (
        SecurityDeclaredConnectionService Sut,
        Mock<ISecurityDeclaredConnectionRepository> Repository,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(
        bool failAudit = false,
        Mock<ISecurityDeclaredConnectionRepository>? repository = null,
        Mock<IAuditService>? audit = null)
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

        Mock<ISecurityDeclaredConnectionRepository> repo = repository ?? new Mock<ISecurityDeclaredConnectionRepository>();
        Mock<IAuditService> auditService = audit ?? new Mock<IAuditService>();

        if (failAudit)
        {
            auditService
                .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit write failed"));
        }
        else if (audit is null)
        {
            auditService
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.SecurityDeclaredConnectionCreated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);

            auditService
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType != AuditEventTypes.SecurityDeclaredConnectionCreated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        SecurityDeclaredConnectionService sut = new(
            repo.Object,
            auditService.Object,
            factory.Object,
            NullLogger<SecurityDeclaredConnectionService>.Instance);

        return (sut, repo, unitOfWork, order);
    }

    private static SecurityDeclaredConnectionCreateRequest CreateValidCreateRequest()
    {
        DateTime utcNow = DateTime.UtcNow;
        return new SecurityDeclaredConnectionCreateRequest
        {
            FromCloudResourceId = FromCloudResourceId,
            ToCloudResourceId = ToCloudResourceId,
            RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddDays(30),
            RequestedByActorKey = "requester@test",
            ApprovedByActorKey = "approver@test",
        };
    }
}