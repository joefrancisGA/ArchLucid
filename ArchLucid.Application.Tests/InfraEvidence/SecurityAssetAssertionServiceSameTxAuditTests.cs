using System.Data;

using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>TB-956: co-commit SecurityAssetAssertion mutates with Required durable audit.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityAssetAssertionServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid CloudResourceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task CreateAsync_WhenSqlUnitOfWorkAvailable_CoCommitsInsertAndRequiredAudit()
    {
        (SecurityAssetAssertionService sut,
            Mock<ISecurityAssetAssertionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<SecurityAssetAssertionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("insert"))
            .Returns(Task.CompletedTask);

        SecurityAssetAssertionCreateResult result = await sut.CreateAsync(
            Scope,
            CreateValidCreateRequest());

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("insert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (SecurityAssetAssertionService sut,
            Mock<ISecurityAssetAssertionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<SecurityAssetAssertionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.CreateAsync(Scope, CreateValidCreateRequest());

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid assertionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        DateTime utcNow = DateTime.UtcNow;

        Mock<ISecurityAssetAssertionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                assertionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityAssetAssertionRecord
            {
                AssertionId = assertionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                CloudResourceId = CloudResourceId,
                Rationale = "rationale",
                ExpirationUtc = utcNow.AddDays(30),
                Status = SecurityAssetAssertionStatus.Active,
                RequestedByActorKey = "req",
                ApprovedByActorKey = "app",
                PayloadHashSha256 = [1],
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            });

        (SecurityAssetAssertionService sut, _, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true);

        repository
            .Setup(r => r.RevokeInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityAssetAssertionRevokeMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RevokeAsync(Scope, assertionId, "revoker@test");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RenewAsync_WhenSqlUnitOfWorkAvailable_CoCommitsRenewalAndRequiredAudit()
    {
        Guid assertionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        DateTime utcNow = DateTime.UtcNow;

        Mock<ISecurityAssetAssertionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                assertionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateActiveAssertion(assertionId, utcNow));

        (SecurityAssetAssertionService sut, Mock<ISecurityAssetAssertionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut(repository: repository);

        repo
            .Setup(r => r.UpdateRenewalInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityAssetAssertionRenewalMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("renew"))
            .Returns(Task.CompletedTask);

        SecurityAssetAssertionRenewResult result = await sut.RenewAsync(
            Scope,
            assertionId,
            CreateValidRenewRequest(utcNow));

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("renew", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RenewAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid assertionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        DateTime utcNow = DateTime.UtcNow;

        Mock<ISecurityAssetAssertionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                assertionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateActiveAssertion(assertionId, utcNow));

        (SecurityAssetAssertionService sut, Mock<ISecurityAssetAssertionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true);

        repo
            .Setup(r => r.UpdateRenewalInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityAssetAssertionRenewalMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RenewAsync(Scope, assertionId, CreateValidRenewRequest(utcNow));

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SweepExpiredAsync_WhenSqlUnitOfWorkAvailable_CoCommitsExpiryProcessedAndRequiredAudit()
    {
        Guid assertionId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        DateTime utcNow = DateTime.UtcNow;
        SecurityAssetAssertionRecord expired = CreateExpiredAssertion(assertionId, utcNow);

        Mock<ISecurityAssetAssertionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        Mock<IProjectScopedOperationalSecurityFindingRepository> findings = new();
        findings
            .Setup(f => f.ListByCloudResourceIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                CloudResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        (SecurityAssetAssertionService sut, Mock<ISecurityAssetAssertionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut(repository: repository, findingRepository: findings);

        repo
            .Setup(r => r.MarkExpiryProcessedInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityAssetAssertionExpiryProcessedMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mark-expiry-processed"))
            .Returns(Task.CompletedTask);

        SecurityAssetAssertionExpirySweepResult result = await sut.SweepExpiredAsync(Scope);

        result.ExpiredCount.Should().Be(1);
        order.Should().Equal("mark-expiry-processed", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SweepExpiredAsync_WhenSqlRequiredExpiryProcessedAuditFails_RollsBackWithoutCommit()
    {
        Guid assertionId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        DateTime utcNow = DateTime.UtcNow;
        SecurityAssetAssertionRecord expired = CreateExpiredAssertion(assertionId, utcNow);

        Mock<ISecurityAssetAssertionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        Mock<IProjectScopedOperationalSecurityFindingRepository> findings = new();
        findings
            .Setup(f => f.ListByCloudResourceIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                CloudResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        (SecurityAssetAssertionService sut, Mock<ISecurityAssetAssertionRepository> repo, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true, findingRepository: findings);

        repo
            .Setup(r => r.MarkExpiryProcessedInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<SecurityAssetAssertionExpiryProcessedMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.SweepExpiredAsync(Scope);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    private static (
        SecurityAssetAssertionService Sut,
        Mock<ISecurityAssetAssertionRepository> Repository,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(
        bool failAudit = false,
        Mock<ISecurityAssetAssertionRepository>? repository = null,
        Mock<IProjectScopedOperationalSecurityFindingRepository>? findingRepository = null)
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

        Mock<ISecurityAssetAssertionRepository> repo = repository ?? new Mock<ISecurityAssetAssertionRepository>();
        if (repository is null)
        {
            repo.Setup(r => r.ListByScopeAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        }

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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.SecurityAssetAssertionCreated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);

            audit
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType != AuditEventTypes.SecurityAssetAssertionCreated),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        Mock<IProjectScopedOperationalSecurityFindingRepository> findings =
            findingRepository ?? new Mock<IProjectScopedOperationalSecurityFindingRepository>();

        SecurityAssetAssertionService sut = new(
            repo.Object,
            findings.Object,
            Mock.Of<ICloudResourceIdentityDirectory>(),
            audit.Object,
            factory.Object,
            NullLogger<SecurityAssetAssertionService>.Instance);

        return (sut, repo, unitOfWork, order);
    }

    private static SecurityAssetAssertionRecord CreateActiveAssertion(Guid assertionId, DateTime utcNow) =>
        new()
        {
            AssertionId = assertionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            CloudResourceId = CloudResourceId,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddDays(30),
            Status = SecurityAssetAssertionStatus.Active,
            RequestedByActorKey = "requester@test",
            ApprovedByActorKey = "approver@test",
            PayloadHashSha256 = [1],
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

    private static SecurityAssetAssertionRecord CreateExpiredAssertion(Guid assertionId, DateTime utcNow) =>
        new()
        {
            AssertionId = assertionId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            CloudResourceId = CloudResourceId,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddMinutes(-10),
            Status = SecurityAssetAssertionStatus.Expired,
            RequestedByActorKey = "requester@test",
            ApprovedByActorKey = "approver@test",
            PayloadHashSha256 = [1],
            CreatedUtc = utcNow.AddDays(-40),
            UpdatedUtc = utcNow,
        };

    private static SecurityAssetAssertionRenewRequest CreateValidRenewRequest(DateTime utcNow) =>
        new()
        {
            ExpirationUtc = utcNow.AddDays(60),
            RenewedByActorKey = "renewer@test",
            ApprovedByActorKey = "approver@test",
        };

    private static SecurityAssetAssertionCreateRequest CreateValidCreateRequest()
    {
        DateTime utcNow = DateTime.UtcNow;
        return new SecurityAssetAssertionCreateRequest
        {
            CloudResourceId = CloudResourceId,
            DataSensitivity = SecurityAssetDataSensitivity.Phi,
            RegulatoryClass = SecurityAssetRegulatoryClass.Hipaa,
            DeploymentEnvironment = SecurityAssetDeploymentEnvironment.Production,
            BusinessCriticality = SecurityAssetBusinessCriticality.High,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddDays(30),
            RequestedByActorKey = "requester@test",
            ApprovedByActorKey = "approver@test",
        };
    }
}