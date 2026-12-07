using System.Data;

using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.InfraEvidence.OperationalSecurityExceptions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>TB-956: co-commit operational security exception mutates with Required durable audit.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalSecurityExceptionServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task CreateAsync_WhenSqlUnitOfWorkAvailable_CoCommitsInsertAndRequiredAudit()
    {
        (OperationalSecurityExceptionService sut,
            Mock<IOperationalSecurityExceptionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<OperationalSecurityExceptionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("insert"))
            .Returns(Task.CompletedTask);

        OperationalSecurityExceptionCreateResult result = await sut.CreateAsync(
            Scope,
            CreateValidCreateRequest(cloudResourceOnly: true));

        result.Succeeded.Should().BeTrue();
        order.Should().Equal("insert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (OperationalSecurityExceptionService sut,
            Mock<IOperationalSecurityExceptionRepository> repository,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.InsertAsync(
                It.IsAny<OperationalSecurityExceptionRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.CreateAsync(Scope, CreateValidCreateRequest(cloudResourceOnly: true));

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid exceptionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        DateTime utcNow = DateTime.UtcNow;

        Mock<IOperationalSecurityExceptionRepository> repository = new();
        repository
            .Setup(r => r.TryGetByIdInScopeAsync(
                Scope.ToProjectScopeKey(),
                exceptionId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSecurityExceptionRecord
            {
                ExceptionId = exceptionId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                CloudResourceId = Guid.NewGuid(),
                OwnerActorKeysJson = "[]",
                Rationale = new string('r', FindingDispositionValidation.MinimumRationaleLength),
                ExpirationUtc = utcNow.AddDays(30),
                Status = OperationalSecurityExceptionStatus.Active,
                RequestedByActorKey = "req",
                ApprovedByActorKey = "app",
                PayloadHashSha256 = [1],
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            });

        (OperationalSecurityExceptionService sut, _, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(repository: repository, failAudit: true);

        repository
            .Setup(r => r.RevokeInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperationalSecurityExceptionRevokeMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.RevokeAsync(Scope, exceptionId, "revoker@test");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SweepExpiredAsync_WhenSqlUnitOfWorkAvailable_CoCommitsExpiryProcessedAndRequiredAudit()
    {
        Guid exceptionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        DateTime utcNow = DateTime.UtcNow;

        Mock<IOperationalSecurityExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredInScopeAsync(Scope.ToProjectScopeKey(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new OperationalSecurityExceptionRecord
                {
                    ExceptionId = exceptionId,
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId,
                    CloudResourceId = Guid.NewGuid(),
                    OwnerActorKeysJson = "[]",
                    Rationale = new string('r', FindingDispositionValidation.MinimumRationaleLength),
                    ExpirationUtc = utcNow.AddMinutes(-5),
                    Status = OperationalSecurityExceptionStatus.Expired,
                    RequestedByActorKey = "req",
                    ApprovedByActorKey = "app",
                    PayloadHashSha256 = [1],
                    CreatedUtc = utcNow.AddDays(-1),
                    UpdatedUtc = utcNow,
                },
            ]);

        (OperationalSecurityExceptionService sut, _, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut(repository: repository);

        repository
            .Setup(r => r.MarkExpiryProcessedInScopeAsync(
                Scope.ToProjectScopeKey(),
                It.IsAny<OperationalSecurityExceptionExpiryProcessedMutation>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("expiry-processed"))
            .Returns(Task.CompletedTask);

        OperationalSecurityExceptionExpirySweepResult result =
            await sut.SweepExpiredAsync(Scope, CancellationToken.None);

        result.ExpiredCount.Should().Be(1);
        order.Should().Equal("expiry-processed", "audit", "commit");
    }

    private static (
        OperationalSecurityExceptionService Sut,
        Mock<IOperationalSecurityExceptionRepository> Repository,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(
        bool failAudit = false,
        Mock<IOperationalSecurityExceptionRepository>? repository = null)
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

        Mock<IOperationalSecurityExceptionRepository> repo = repository ?? new Mock<IOperationalSecurityExceptionRepository>();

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
                .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        OperationalSecurityExceptionService sut = new(
            repo.Object,
            Mock.Of<IProjectScopedOperationalSecurityFindingRepository>(),
            audit.Object,
            factory.Object,
            NullLogger<OperationalSecurityExceptionService>.Instance);

        return (sut, repo, unitOfWork, order);
    }

    private static OperationalSecurityExceptionCreateRequest CreateValidCreateRequest(bool cloudResourceOnly)
    {
        DateTime utcNow = DateTime.UtcNow;
        return new OperationalSecurityExceptionCreateRequest
        {
            FindingId = cloudResourceOnly ? null : Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            CloudResourceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            OwnerActorKeys = ["owner-1"],
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddDays(30),
            RequestedByActorKey = "requester@test",
            ApprovedByActorKey = "approver@test",
        };
    }
}