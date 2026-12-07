using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Decisioning.DecisionTraces;
using PersistenceDecisionTraceDto = ArchLucid.Contracts.Persistence.DecisionTraces.DecisionTraceDto;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Repositories;
using ArchLucid.TestSupport;

using System.Data;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Finalization;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ManifestFinalizationServiceTests
{
    private const string VerifiedManifestHash =
        "ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789";

    [Fact]
    public async Task FinalizeAsync_throws_ConflictException_on_scope_mismatch_before_unit_of_work_created()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext callerScope = new()
        {
            TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        };
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(callerScope);
        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(callerScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runId,
                TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                WorkspaceId = callerScope.WorkspaceId,
                ScopeProjectId = callerScope.ProjectId,
            });
        Mock<IArchLucidUnitOfWorkFactory> unitFactory = new(MockBehavior.Strict);
        ManifestFinalizationRequest request = CreateMinimalRequest(runId, Guid.NewGuid());

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            unitOfWorkFactory: unitFactory.Object);

        Func<Task> act = () => sut.FinalizeAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*Finalize*");
        unitFactory.Verify(f => f.CreateAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FinalizeAsync_evicts_superseded_manifest_after_sql_commit(bool evictionFails)
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid supersededId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);
        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId,
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                FindingsSnapshotId = findingsId,
            });

        bool committed = false;
        IDbConnection connection = Mock.Of<IDbConnection>();
        IDbTransaction transaction = Mock.Of<IDbTransaction>();
        Mock<IArchLucidUnitOfWork> unit = new();
        unit.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        unit.SetupGet(x => x.Connection).Returns(connection);
        unit.SetupGet(x => x.Transaction).Returns(transaction);
        unit.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => committed = true).Returns(Task.CompletedTask);
        Mock<IArchLucidUnitOfWorkFactory> unitFactory = new();
        unitFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unit.Object);
        Mock<IManifestFinalizationSqlRepository> sql = new();
        sql.Setup(x => x.LockRunForFinalizationAsync(scope, runId, connection, transaction, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManifestFinalizationLockedRunRow
            {
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                FindingsSnapshotId = findingsId,
                RowVersionStamp = [1],
            });

        ManifestDocument persisted = CreateMinimalManifest(runId, findingsId, traceId);
        Mock<IGoldenManifestRepository> manifests = new();
        manifests.Setup(m => m.SaveAsync(It.IsAny<GoldenManifest>(), scope, It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(), It.IsAny<CancellationToken>(), connection, transaction,
                It.IsAny<ManifestDocument>()))
            .ReturnsAsync(persisted);
        manifests.Setup(m => m.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope, persisted.ManifestId, connection, transaction, It.IsAny<CancellationToken>()))
            .ReturnsAsync([supersededId]);

        List<bool> evictionOrder = [];
        Mock<IHotPathReadCache> cache = new();
        cache.Setup(c => c.RemoveAsync(HotPathCacheKeys.Manifest(scope, supersededId), It.IsAny<CancellationToken>()))
            .Callback(() => evictionOrder.Add(committed))
            .Returns(evictionFails ? Task.FromException(new InvalidOperationException("Cache unavailable")) : Task.CompletedTask);
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unit.Object, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object, runRepository: runs.Object,
            goldenManifestRepository: new CachingGoldenManifestRepository(manifests.Object, cache.Object),
            unitOfWorkFactory: unitFactory.Object, sqlRepository: sql.Object, auditService: audit.Object);

        ManifestFinalizationResult result = await sut.FinalizeAsync(CreateMinimalRequest(runId, findingsId, traceId));

        result.ManifestId.Should().Be(persisted.ManifestId);
        result.CommitCompletedEchoCoCommitted.Should().BeTrue();
        evictionOrder.Should().Equal(true);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.Run.CommitCompleted),
                unit.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task FinalizeAsync_sql_path_logs_CommitCompleted_inside_transaction_before_commit()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);
        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId,
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                FindingsSnapshotId = findingsId,
            });

        bool committed = false;
        int commitCompletedBeforeCommit = 0;
        IDbConnection connection = Mock.Of<IDbConnection>();
        IDbTransaction transaction = Mock.Of<IDbTransaction>();
        Mock<IArchLucidUnitOfWork> unit = new();
        unit.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        unit.SetupGet(x => x.Connection).Returns(connection);
        unit.SetupGet(x => x.Transaction).Returns(transaction);
        unit.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => committed = true)
            .Returns(Task.CompletedTask);
        Mock<IArchLucidUnitOfWorkFactory> unitFactory = new();
        unitFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unit.Object);
        Mock<IManifestFinalizationSqlRepository> sql = new();
        sql.Setup(x => x.LockRunForFinalizationAsync(scope, runId, connection, transaction, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManifestFinalizationLockedRunRow
            {
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                FindingsSnapshotId = findingsId,
                RowVersionStamp = [1],
            });
        sql.Setup(x => x.ExecuteFinalizeProcedureAsync(It.IsAny<ManifestFinalizationProcedureRequest>(), connection, transaction,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        ManifestDocument persisted = CreateMinimalManifest(runId, findingsId, traceId);
        Mock<IGoldenManifestRepository> manifests = new();
        manifests.Setup(m => m.SaveAsync(It.IsAny<GoldenManifest>(), scope, It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(), It.IsAny<CancellationToken>(), connection, transaction,
                It.IsAny<ManifestDocument>()))
            .ReturnsAsync(persisted);
        manifests.Setup(m => m.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope, persisted.ManifestId, connection, transaction, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unit.Object, It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, IArchLucidUnitOfWork, CancellationToken>((evt, _, _) =>
            {
                if (!committed && evt.EventType == AuditEventTypes.Run.CommitCompleted)
                    commitCompletedBeforeCommit++;
            })
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            goldenManifestRepository: manifests.Object,
            unitOfWorkFactory: unitFactory.Object,
            sqlRepository: sql.Object,
            auditService: audit.Object);

        ManifestFinalizationResult result = await sut.FinalizeAsync(CreateMinimalRequest(runId, findingsId, traceId));

        result.CommitCompletedEchoCoCommitted.Should().BeTrue();
        commitCompletedBeforeCommit.Should().Be(1);
        committed.Should().BeTrue();
    }

    [SkippableFact]
    public async Task FinalizeAsync_throws_when_request_is_null()
    {
        ManifestFinalizationService sut = CreateSut();

        Func<Task> act = async () => await sut.FinalizeAsync(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_path_throws_InvalidOperation_when_findings_snapshot_mismatch()
    {
        Guid runId = Guid.NewGuid();
        Guid expectedFindings = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = Guid.NewGuid()
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(runId, expectedFindings);

        Func<Task> act = async () => await sut.FinalizeAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Findings*");
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_path_throws_when_findings_generation_not_sealed()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        Mock<IFindingsSnapshotRepository> findings = new();
        findings.Setup(f => f.GetByIdAsync(scope, findingsId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new FindingsSnapshot { FindingsSnapshotId = findingsId, GenerationStatus = FindingsSnapshotGenerationStatus.Generating, Findings = [] });

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            findingsSnapshotRepository: findings.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(
            runId,
            findingsId,
            findingsGenerationStatus: FindingsSnapshotGenerationStatus.Generating);

        Func<Task> act = async () => await sut.FinalizeAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*not eligible*");
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_path_throws_ConflictException_when_run_status_invalid()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.Failed),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(runId, findingsId);

        Func<Task> act = async () => await sut.FinalizeAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_path_calls_UpdateAsync_EnqueueAsync_and_LogAsync_on_success()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "proj",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        Mock<IDecisionTraceRepository> traces = new();
        traces.Setup(t => t.SaveAsync(It.IsAny<PersistenceDecisionTraceDto>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IGoldenManifestRepository> golden = new();
        ManifestDocument persisted = CreateMinimalManifest(runId, findingsId, traceId);
        golden.Setup(g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                scope,
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                null,
                null,
                It.IsAny<ManifestDocument>()))
            .ReturnsAsync(persisted);

        golden.Setup(g => g.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope,
                persisted.ManifestId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> outbox = new();
        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            decisionTraceRepository: traces.Object,
            goldenManifestRepository: golden.Object,
            auditService: audit.Object,
            integrationEventOutbox: outbox.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(runId, findingsId, traceId);

        ManifestFinalizationResult result = await sut.FinalizeAsync(request, CancellationToken.None);

        result.WasIdempotentReturn.Should().BeFalse();
        result.ManifestId.Should().Be(persisted.ManifestId);
        result.CommitCompletedEchoCoCommitted.Should().BeTrue();
        runs.Verify(
            r => r.UpdateAsync(It.Is<RunRecord>(h => h.LegacyRunStatus == nameof(ArchitectureRunStatus.Committed)),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ManifestFinalized),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.Run.CommitCompleted),
                It.IsAny<CancellationToken>()),
            Times.Once);
        outbox.Verify(
            o => o.EnqueueAsync(
                runId,
                IntegrationEventTypes.ManifestFinalizedV1,
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_emits_ManifestSuperseded_when_repository_returns_superseded_ids()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid supersededManifestId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "proj",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        Mock<IDecisionTraceRepository> traces = new();
        traces.Setup(t => t.SaveAsync(It.IsAny<PersistenceDecisionTraceDto>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IGoldenManifestRepository> golden = new();
        ManifestDocument persisted = CreateMinimalManifest(runId, findingsId, traceId);
        golden.Setup(g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                scope,
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                null,
                null,
                It.IsAny<ManifestDocument>()))
            .ReturnsAsync(persisted);

        golden.Setup(g => g.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope,
                persisted.ManifestId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { supersededManifestId });

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> outbox = new();
        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            decisionTraceRepository: traces.Object,
            goldenManifestRepository: golden.Object,
            auditService: audit.Object,
            integrationEventOutbox: outbox.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(runId, findingsId, traceId);

        await sut.FinalizeAsync(request, CancellationToken.None);

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.ManifestSuperseded && e.ManifestId == supersededManifestId),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ManifestFinalized),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_returns_idempotent_when_run_already_committed()
    {
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
            GoldenManifestId = manifestId,
            CurrentManifestVersion = "v2",
            FindingsSnapshotId = Guid.NewGuid()
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        ManifestFinalizationService sut = CreateSut(scopeProvider: scopeProvider.Object, runRepository: runs.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(runId, header.FindingsSnapshotId!.Value);

        ManifestFinalizationResult result = await sut.FinalizeAsync(request, CancellationToken.None);

        result.WasIdempotentReturn.Should().BeTrue();
        result.ManifestId.Should().Be(manifestId);
        result.ManifestVersion.Should().Be("v2");
        result.PersistedManifest.Should().BeNull();
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_skips_trace_and_manifest_save_when_pipeline_artifacts_already_persisted()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "proj",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        Mock<IDecisionTraceRepository> traces = new();
        traces.Setup(t => t.SaveAsync(It.IsAny<PersistenceDecisionTraceDto>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IGoldenManifestRepository> golden = new();
        ManifestDocument existingManifest = CreateMinimalManifest(runId, findingsId, traceId);
        golden.Setup(g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                scope,
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>(),
                It.IsAny<ManifestDocument>()))
            .ReturnsAsync(existingManifest);
        golden.Setup(g => g.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope,
                existingManifest.ManifestId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> outbox = new();
        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            decisionTraceRepository: traces.Object,
            goldenManifestRepository: golden.Object,
            auditService: audit.Object,
            integrationEventOutbox: outbox.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(
            runId,
            findingsId,
            traceId,
            skipPersistingPipelineArtifacts: true,
            manifestModel: existingManifest);

        ManifestFinalizationResult result = await sut.FinalizeAsync(request, CancellationToken.None);

        result.WasIdempotentReturn.Should().BeFalse();
        result.ManifestId.Should().Be(existingManifest.ManifestId);
        traces.Verify(
            t => t.SaveAsync(It.IsAny<PersistenceDecisionTraceDto>(), It.IsAny<CancellationToken>()),
            Times.Once);
        golden.Verify(
            g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                It.IsAny<ScopeContext>(),
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>(),
                It.IsAny<ManifestDocument>()),
            Times.Once);
        runs.Verify(
            r => r.UpdateAsync(It.Is<RunRecord>(h => h.LegacyRunStatus == nameof(ArchitectureRunStatus.Committed)),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    [SkippableFact]
    public async Task FinalizeAsync_legacy_reseals_stale_pipeline_hash_after_commit_time_fields()
    {
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        ManifestHashService hasher = new();
        ManifestDocument model = CreateMinimalManifest(runId, findingsId, traceId);
        model.FeasibilityVerdict = new FeasibilityVerdict
        {
            Kind = FeasibilityVerdictKind.Feasible,
            Summary = "Test manifest is feasible.",
            TransparencyTrail = new TransparencyTrail(),
        };
        string pipelineHash = hasher.ComputeHash(model);
        model.ArchitectureVersionId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        model.CreateTimeArchitectureVersionContentHashSha256 =
            "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";
        model.ManifestHash = pipelineHash;

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "proj",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        SaveContractsManifestOptions? capturedKeying = null;
        Mock<IGoldenManifestRepository> golden = new();
        golden.Setup(g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                scope,
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>(),
                It.IsAny<ManifestDocument>()))
            .Callback<GoldenManifest, ScopeContext, SaveContractsManifestOptions, IManifestHashService, CancellationToken, IDbConnection?, IDbTransaction?, ManifestDocument?>(
                (_, _, keying, _, _, _, _, _) => capturedKeying = keying)
            .ReturnsAsync(model);
        golden.Setup(g => g.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope,
                model.ManifestId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(q => q.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = model });

        Mock<IIntegrationEventOutboxRepository> outbox = new();
        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ManifestFinalizationService sut = CreateSut(
            scopeProvider: scopeProvider.Object,
            runRepository: runs.Object,
            goldenManifestRepository: golden.Object,
            manifestHashService: hasher,
            authorityQueryService: authority.Object,
            integrationEventOutbox: outbox.Object);

        ManifestFinalizationRequest request = CreateMinimalRequest(
            runId,
            findingsId,
            traceId,
            manifestModel: model,
            precomputedManifestHash: pipelineHash);

        ManifestFinalizationResult result = await sut.FinalizeAsync(request, CancellationToken.None);

        result.WasIdempotentReturn.Should().BeFalse();
        capturedKeying.Should().NotBeNull();
        capturedKeying!.PrecomputedManifestHash.Should().NotBe(pipelineHash);
        capturedKeying.PrecomputedManifestHash.Should().Be(model.ManifestHash);
        hasher.ComputeHash(model).Should().Be(model.ManifestHash);
    }

    private static ManifestFinalizationRequest CreateMinimalRequest(
        Guid runId,
        Guid findingsId,
        Guid? decisionTraceId = null,
        bool skipPersistingPipelineArtifacts = false,
        ManifestDocument? manifestModel = null,
        FindingsSnapshotGenerationStatus findingsGenerationStatus = FindingsSnapshotGenerationStatus.Complete,
        string? precomputedManifestHash = null)
    {
        Guid tid = decisionTraceId ?? Guid.NewGuid();
        DecisionTrace trace = RuleAuditTrace.From(
            new RuleAuditTracePayload
            {
                DecisionTraceId = tid,
                RunId = runId,
                TenantId = Guid.NewGuid(),
                WorkspaceId = Guid.NewGuid(),
                ProjectId = Guid.NewGuid(),
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                RuleSetId = "rs",
                RuleSetVersion = "1",
                RuleSetHash = "h",
                AppliedRuleIds = [],
                AcceptedFindingIds = [],
                RejectedFindingIds = [],
                Notes = [],
            });

        ManifestDocument model = manifestModel ?? CreateMinimalManifest(runId, findingsId, tid);

        if (model.FeasibilityVerdict is null)
        {
            model.FeasibilityVerdict = new FeasibilityVerdict
            {
                Kind = FeasibilityVerdictKind.Feasible,
                Summary = "Test manifest is feasible.",
                TransparencyTrail = new TransparencyTrail(),
            };
        }

        return new ManifestFinalizationRequest
        {
            RunId = runId,
            ExpectedFindingsSnapshotId = findingsId,
            ActorUserId = "u1",
            ActorUserName = "User One",
            ManifestModel = model,
            PreloadedFindingsSnapshot = new FindingsSnapshot
            {
                FindingsSnapshotId = findingsId,
                GenerationStatus = findingsGenerationStatus,
                Findings = [],
            },
            PreloadedScopePolicyPackAssignments = Array.Empty<PolicyPackAssignment>(),
            Contract = new GoldenManifest
            {
                RunId = runId.ToString("N"),
                SystemName = "Sys",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1" },
            },
            Keying = new SaveContractsManifestOptions
            {
                ManifestId = model.ManifestId,
                RunId = model.RunId,
                ContextSnapshotId = model.ContextSnapshotId,
                GraphSnapshotId = model.GraphSnapshotId,
                FindingsSnapshotId = model.FindingsSnapshotId,
                DecisionTraceId = tid,
                RuleSetId = model.RuleSetId,
                RuleSetVersion = model.RuleSetVersion,
                RuleSetHash = model.RuleSetHash,
                CreatedUtc = model.CreatedUtc,
                PrecomputedManifestHash = precomputedManifestHash,
            },
            Trace = trace,
            SkipPersistingPipelineArtifacts = skipPersistingPipelineArtifacts,
            PreloadedArchitectureRequest = new ArchitectureRequest
            {
                SystemName = "Sys",
                CloudProvider = CloudProvider.Azure,
            },
        };
    }

    private static ManifestDocument CreateMinimalManifest(Guid runId, Guid findingsId, Guid decisionTraceId)
    {
        return new ManifestDocument
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            ManifestId = Guid.NewGuid(),
            RunId = runId,
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            FindingsSnapshotId = findingsId,
            DecisionTraceId = decisionTraceId,
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            ManifestHash = VerifiedManifestHash,
            RuleSetId = "rs",
            RuleSetVersion = "1",
            RuleSetHash = "rh",
        };
    }

    private static ManifestFinalizationService CreateSut(
        IScopeContextProvider? scopeProvider = null,
        IRunRepository? runRepository = null,
        IDecisionTraceRepository? decisionTraceRepository = null,
        IGoldenManifestRepository? goldenManifestRepository = null,
        IManifestHashService? manifestHashService = null,
        IAuditService? auditService = null,
        IIntegrationEventOutboxRepository? integrationEventOutbox = null,
        IFindingsSnapshotRepository? findingsSnapshotRepository = null,
        IAuthorityQueryService? authorityQueryService = null,
        IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
        IManifestFinalizationSqlRepository? sqlRepository = null)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        Mock<IManifestHashService> defaultHasher = new();
        defaultHasher
            .Setup(h => h.ComputeHash(It.IsAny<ManifestDocument>()))
            .Returns(VerifiedManifestHash);

        Mock<IAuthorityQueryService> defaultAuthorityQuery = new();
        defaultAuthorityQuery
            .Setup(q => q.GetRunDetailForManifestCompareAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScopeContext _, Guid runId, CancellationToken __) => new RunDetailDto
            {
                GoldenManifest = new ManifestDocument
                {
                    RunId = runId,
                    ManifestHash = VerifiedManifestHash,
                },
            });

        return new ManifestFinalizationService(
            unitOfWorkFactory ?? ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory(),
            scopeProvider ?? scope.Object,
            runRepository ?? Mock.Of<IRunRepository>(),
            findingsSnapshotRepository ?? CreateDefaultFindingsSnapshotRepository(),
            decisionTraceRepository ?? Mock.Of<IDecisionTraceRepository>(),
            goldenManifestRepository ?? Mock.Of<IGoldenManifestRepository>(),
            manifestHashService ?? defaultHasher.Object,
            authorityQueryService ?? defaultAuthorityQuery.Object,
            auditService ?? Mock.Of<IAuditService>(),
            integrationEventOutbox ?? Mock.Of<IIntegrationEventOutboxRepository>(),
            sqlRepository ?? Mock.Of<IManifestFinalizationSqlRepository>(),
            new RunStateTransitionService(),
            Mock.Of<ICommittedEffectiveGovernanceSnapshotCapturer>(),
            Mock.Of<ICommittedReviewStandardsSnapshotCapturer>(),
            NullLogger<ManifestFinalizationService>.Instance);
    }

    private static IFindingsSnapshotRepository CreateDefaultFindingsSnapshotRepository()
    {
        Mock<IFindingsSnapshotRepository> mock = new();
        mock.Setup(f => f.GetByIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScopeContext _, Guid id, CancellationToken __) =>
                new FindingsSnapshot { FindingsSnapshotId = id, GenerationStatus = FindingsSnapshotGenerationStatus.Complete, Findings = [] });

        return mock.Object;
    }
}
