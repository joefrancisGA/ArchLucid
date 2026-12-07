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

    private static (
        SecurityAssetAssertionService Sut,
        Mock<ISecurityAssetAssertionRepository> Repository,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(
        bool failAudit = false,
        Mock<ISecurityAssetAssertionRepository>? repository = null)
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

        SecurityAssetAssertionService sut = new(
            repo.Object,
            Mock.Of<IProjectScopedOperationalSecurityFindingRepository>(),
            audit.Object,
            factory.Object,
            NullLogger<SecurityAssetAssertionService>.Instance);

        return (sut, repo, unitOfWork, order);
    }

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