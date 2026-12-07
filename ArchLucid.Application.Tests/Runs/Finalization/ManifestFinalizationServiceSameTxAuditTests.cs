using System.Data;

using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.DecisionTraces;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Finalization;

/// <summary>TB-956: co-commit Required <see cref="AuditEventTypes.ManifestFinalized" /> on legacy sequential finalize when SQL UoW is available.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ManifestFinalizationServiceSameTxAuditTests
{
    private const string VerifiedManifestHash =
        "ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789";

    [Fact]
    public async Task FinalizeLegacyAsync_WhenSqlUnitOfWorkAvailable_CoCommitsRunUpdateRequiredAuditAndOutboxBeforeCommit()
    {
        (ScopeContext scope, ManifestFinalizationRequest request) = CreateScopedRequest();

        (
            ManifestFinalizationService sut,
            Mock<IRunRepository> runs,
            Mock<IAuditService> audit,
            Mock<IIntegrationEventOutboxRepository> outbox,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateLegacySut(scope, request, sqlMode: true);

        runs.Setup(r => r.UpdateAsync(
                It.IsAny<RunRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("update"))
            .Returns(Task.CompletedTask);

        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("audit"))
            .Returns(Task.CompletedTask);

        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction,
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("outbox"))
            .Returns(Task.CompletedTask);

        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);

        await sut.FinalizeLegacyAsync(scope, request, unitOfWork.Object, CancellationToken.None);

        // Required ManifestFinalized co-commits before Commit; CommitCompleted echo is post-commit (no UoW enlist).
        order.Should().Equal("update", "audit", "outbox", "commit");
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ManifestFinalized),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task FinalizeLegacyAsync_WhenSqlRequiredAuditFails_DoesNotCommit()
    {
        (ScopeContext scope, ManifestFinalizationRequest request) = CreateScopedRequest();

        (
            ManifestFinalizationService sut,
            Mock<IRunRepository> runs,
            Mock<IAuditService> audit,
            Mock<IIntegrationEventOutboxRepository> outbox,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateLegacySut(scope, request, sqlMode: true);

        runs.Setup(r => r.UpdateAsync(
                It.IsAny<RunRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.FinalizeLegacyAsync(scope, request, unitOfWork.Object, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task FinalizeAsync_WhenInMemoryUnitOfWork_CommitsBeforeRequiredAudit()
    {
        (ScopeContext scope, ManifestFinalizationRequest request) = CreateScopedRequest();

        List<string> order = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        (
            ManifestFinalizationService sut,
            Mock<IRunRepository> runs,
            Mock<IAuditService> audit,
            Mock<IIntegrationEventOutboxRepository> outbox,
            _,
            _) = CreateLegacySut(scope, request, sqlMode: false, unitOfWorkFactory: factory.Object);

        runs.Setup(r => r.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Callback(() => order.Add("update"))
            .Returns(Task.CompletedTask);

        outbox.Setup(o => o.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("outbox"))
            .Returns(Task.CompletedTask);

        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("audit"))
            .Returns(Task.CompletedTask);

        await sut.FinalizeAsync(request, CancellationToken.None);

        // InMemory: ManifestFinalized after commit, then CommitCompleted + lifecycle echo (2 more).
        order.Should().Equal("update", "outbox", "commit", "audit", "audit", "audit");
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ManifestFinalized),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static (
        ManifestFinalizationService Sut,
        Mock<IRunRepository> Runs,
        Mock<IAuditService> Audit,
        Mock<IIntegrationEventOutboxRepository> Outbox,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateLegacySut(
        ScopeContext scope,
        ManifestFinalizationRequest request,
        bool sqlMode,
        IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null)
    {
        List<string> order = [];
        Guid runId = request.RunId;
        Guid findingsId = request.ExpectedFindingsSnapshotId;
        Guid traceId = request.Trace.RequireRuleAudit().DecisionTraceId;

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);

        RunRecord header = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "proj",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = findingsId,
        };

        Mock<IRunRepository> runs = new();
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(header);

        Mock<IDecisionTraceRepository> traces = new();
        traces.Setup(t => t.SaveAsync(It.IsAny<ArchLucid.Contracts.Persistence.DecisionTraces.DecisionTraceDto>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        ManifestDocument persisted = request.ManifestModel;
        Mock<IGoldenManifestRepository> golden = new();
        golden.Setup(g => g.SaveAsync(
                It.IsAny<GoldenManifest>(),
                scope,
                It.IsAny<SaveContractsManifestOptions>(),
                It.IsAny<IManifestHashService>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>(),
                It.IsAny<ManifestDocument?>()))
            .ReturnsAsync(persisted);
        golden.Setup(g => g.SupersedeUnreferencedActiveGoldenManifestsAsync(
                scope,
                persisted.ManifestId,
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        Mock<IManifestHashService> hasher = new();
        hasher.Setup(h => h.ComputeHash(It.IsAny<ManifestDocument>())).Returns(VerifiedManifestHash);

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(q => q.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = persisted });

        Mock<IAuditService> audit = new();
        Mock<IIntegrationEventOutboxRepository> outbox = new();

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        if (sqlMode)
        {
            Mock<IDbConnection> connection = new();
            Mock<IDbTransaction> transaction = new();
            transaction.SetupGet(t => t.Connection).Returns(connection.Object);
            unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
            unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
            unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        }
        else
        {
            unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        }

        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        IArchLucidUnitOfWorkFactory factory = unitOfWorkFactory
            ?? ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory();

        ManifestFinalizationService sut = new(
            factory,
            scopeProvider.Object,
            runs.Object,
            Mock.Of<IFindingsSnapshotRepository>(),
            traces.Object,
            golden.Object,
            hasher.Object,
            authority.Object,
            audit.Object,
            outbox.Object,
            Mock.Of<IManifestFinalizationSqlRepository>(),
            new RunStateTransitionService(),
            Mock.Of<ICommittedEffectiveGovernanceSnapshotCapturer>(),
            Mock.Of<ICommittedReviewStandardsSnapshotCapturer>(),
            NullLogger<ManifestFinalizationService>.Instance);

        return (sut, runs, audit, outbox, unitOfWork, order);
    }

    private static ScopeContext CreateScope() => new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    private static (ScopeContext Scope, ManifestFinalizationRequest Request) CreateScopedRequest()
    {
        ScopeContext scope = CreateScope();
        Guid runId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();

        DecisionTrace trace = RuleAuditTrace.From(
            new RuleAuditTracePayload
            {
                DecisionTraceId = traceId,
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                RuleSetId = "rs",
                RuleSetVersion = "1",
                RuleSetHash = "h",
                AppliedRuleIds = [],
                AcceptedFindingIds = [],
                RejectedFindingIds = [],
                Notes = [],
            });

        ManifestDocument model = CreateManifest(scope, runId, findingsId, traceId);

        ManifestFinalizationRequest request = new()
        {
            RunId = runId,
            ExpectedFindingsSnapshotId = findingsId,
            ActorUserId = "u1",
            ActorUserName = "User One",
            ManifestModel = model,
            PreloadedFindingsSnapshot = new FindingsSnapshot
            {
                FindingsSnapshotId = findingsId,
                GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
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
                DecisionTraceId = traceId,
                RuleSetId = model.RuleSetId,
                RuleSetVersion = model.RuleSetVersion,
                RuleSetHash = model.RuleSetHash,
                CreatedUtc = model.CreatedUtc,
            },
            Trace = trace,
            PreloadedArchitectureRequest = new ArchitectureRequest
            {
                SystemName = "Sys",
                CloudProvider = CloudProvider.Azure,
            },
        };

        return (scope, request);
    }

    private static ManifestDocument CreateManifest(ScopeContext scope, Guid runId, Guid findingsId, Guid traceId) => new()
    {
        TenantId = scope.TenantId,
        WorkspaceId = scope.WorkspaceId,
        ProjectId = scope.ProjectId,
        ManifestId = Guid.NewGuid(),
        RunId = runId,
        ContextSnapshotId = Guid.NewGuid(),
        GraphSnapshotId = Guid.NewGuid(),
        FindingsSnapshotId = findingsId,
        DecisionTraceId = traceId,
        CreatedUtc = TimeProvider.System.UtcNowDateTime(),
        ManifestHash = VerifiedManifestHash,
        RuleSetId = "rs",
        RuleSetVersion = "1",
        RuleSetHash = "rh",
        FeasibilityVerdict = new FeasibilityVerdict
        {
            Kind = FeasibilityVerdictKind.Feasible,
            Summary = "ok",
            TransparencyTrail = new TransparencyTrail(),
        },
    };
}