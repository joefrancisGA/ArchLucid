using System.Data;

using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class RunOperatorGovernanceDispositionServiceAuditTests
{
    [Fact]
    public async Task RecordAsync_WhenSqlUnitOfWorkAvailable_CoCommitsDispositionAndRequiredAudit()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        (Mock<IRunRepository> runRepository, Mock<IAuthorityQueryService> authority, Mock<IManifestHashService> hashes) =
            CreateSealedRunMocks(scope, runId);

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

        runRepository
            .Setup(r => r.TrySetOperatorGovernanceDispositionAsync(
                scope,
                runId,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("disposition"))
            .ReturnsAsync(true);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        RunOperatorGovernanceDispositionService sut = CreateSut(
            runRepository.Object,
            auditService.Object,
            authority.Object,
            hashes.Object,
            factory.Object);

        RunOperatorGovernanceDispositionDto result = await sut.RecordAsync(
            runId,
            new RecordRunOperatorGovernanceDispositionRequest
            {
                Decision = RunOperatorGovernanceDecision.Approved,
                Rationale = "ship it",
            },
            scope,
            "operator-1",
            false,
            CancellationToken.None);

        result.RunId.Should().Be(runId);
        sequence.Should().Equal("disposition", "audit", "commit");
        runRepository.Verify(
            r => r.EvictCachedRunAsync(scope, runId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RecordAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        (Mock<IRunRepository> runRepository, Mock<IAuthorityQueryService> authority, Mock<IManifestHashService> hashes) =
            CreateSealedRunMocks(scope, runId);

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

        runRepository
            .Setup(r => r.TrySetOperatorGovernanceDispositionAsync(
                scope,
                runId,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .ReturnsAsync(true);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RunOperatorGovernanceDispositionService sut = CreateSut(
            runRepository.Object,
            auditService.Object,
            authority.Object,
            hashes.Object,
            factory.Object);

        Func<Task> act = () => sut.RecordAsync(
            runId,
            new RecordRunOperatorGovernanceDispositionRequest
            {
                Decision = RunOperatorGovernanceDecision.Approved,
                Rationale = "ship it",
            },
            scope,
            "operator-1",
            false,
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Contain(runId.ToString("N"));

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        runRepository.Verify(
            r => r.EvictCachedRunAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RecordAsync_WhenInMemoryDurableAuditFailsAfterWrite_ThrowsDurableAuditWriteFailedException()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        (Mock<IRunRepository> runRepository, Mock<IAuthorityQueryService> authority, Mock<IManifestHashService> hashes) =
            CreateSealedRunMocks(scope, runId);

        runRepository
            .Setup(r => r.TrySetOperatorGovernanceDispositionAsync(
                scope,
                runId,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RunOperatorGovernanceDispositionService sut = CreateSut(
            runRepository.Object,
            auditService.Object,
            authority.Object,
            hashes.Object,
            ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory());

        Func<Task> act = () => sut.RecordAsync(
            runId,
            new RecordRunOperatorGovernanceDispositionRequest
            {
                Decision = RunOperatorGovernanceDecision.Approved,
                Rationale = "ship it",
            },
            scope,
            "operator-1",
            false,
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Contain(runId.ToString("N"));
    }

    [Fact]
    public async Task RecordAsync_WhenCommittedManifestMissing_DoesNotWriteDispositionOrAudit()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        Mock<IRunRepository> runRepository = new();
        Mock<IAuditService> auditService = new();

        RunOperatorGovernanceDispositionService sut = CreateSut(
            runRepository.Object,
            auditService.Object,
            Mock.Of<IAuthorityQueryService>(),
            Mock.Of<IManifestHashService>(),
            ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory());

        RecordRunOperatorGovernanceDispositionRequest request = new()
        {
            Decision = RunOperatorGovernanceDecision.Approved,
            Rationale = "no unsealed decisions",
        };

        Func<Task> act = () => sut.RecordAsync(runId, request, scope, "operator-1", false, CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>())
            .WithMessage("*committed golden manifest is missing*");

        runRepository.Verify(r => r.TrySetOperatorGovernanceDispositionAsync(
            It.IsAny<ScopeContext>(),
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>(),
            It.IsAny<IDbConnection?>(),
            It.IsAny<IDbTransaction?>()), Times.Never);
        auditService.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static ScopeContext CreateScope() =>
        new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };

    private static (
        Mock<IRunRepository> RunRepository,
        Mock<IAuthorityQueryService> Authority,
        Mock<IManifestHashService> Hashes) CreateSealedRunMocks(ScopeContext scope, Guid runId)
    {
        RunRecord run = new() { RunId = runId };
        Mock<IRunRepository> runRepository = new();
        runRepository
            .Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);
        runRepository
            .Setup(r => r.EvictCachedRunAsync(scope, runId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        string sealedHash = new('a', 64);
        ManifestDocument goldenManifest = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            ManifestHash = sealedHash,
        };

        Mock<IAuthorityQueryService> authorityQueryService = new();
        authorityQueryService
            .Setup(q => q.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { Run = run, GoldenManifest = goldenManifest });

        Mock<IManifestHashService> manifestHashService = new();
        manifestHashService
            .Setup(h => h.ComputeHash(goldenManifest))
            .Returns(sealedHash);

        return (runRepository, authorityQueryService, manifestHashService);
    }

    private static RunOperatorGovernanceDispositionService CreateSut(
        IRunRepository runRepository,
        IAuditService auditService,
        IAuthorityQueryService authorityQueryService,
        IManifestHashService manifestHashService,
        IArchLucidUnitOfWorkFactory unitOfWorkFactory) =>
        new(
            runRepository,
            auditService,
            authorityQueryService,
            manifestHashService,
            unitOfWorkFactory,
            NullLogger<RunOperatorGovernanceDispositionService>.Instance);

    [Fact]
    public async Task RecordAsync_BindsExplicitActorFromActorUserIdParameter()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        (Mock<IRunRepository> runRepository, Mock<IAuthorityQueryService> authority, Mock<IManifestHashService> hashes) =
            CreateSealedRunMocks(scope, runId);

        runRepository
            .Setup(r => r.TrySetOperatorGovernanceDispositionAsync(
                scope,
                runId,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        AuditEvent? captured = null;
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, CancellationToken>((evt, _) => captured = evt)
            .Returns(Task.CompletedTask);

        RunOperatorGovernanceDispositionService sut = CreateSut(
            runRepository.Object,
            auditService.Object,
            authority.Object,
            hashes.Object,
            ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory());

        await sut.RecordAsync(
            runId,
            new RecordRunOperatorGovernanceDispositionRequest
            {
                Decision = RunOperatorGovernanceDecision.Approved,
                Rationale = "explicit actor",
            },
            scope,
            "operator-from-arg",
            false,
            CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.ExplicitActor.Should().BeTrue();
        captured.ActorUserId.Should().Be("operator-from-arg");
        captured.ActorUserName.Should().Be("operator-from-arg");
    }
}
