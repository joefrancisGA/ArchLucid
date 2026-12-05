using System.Data;
using System.Text.Json;

using ArchLucid.Application.Runs;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Requests;
using ArchLucid.Contracts.User;
using ArchLucid.Core.Agents;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authority;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Core.Manifest.Sections;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.KnowledgeGraph.Caching;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Coordination.Retrieval;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.TestSupport;
using ArchLucid.TestSupport.SealedManifest;

using Microsoft.Data.SqlClient;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using FluentAssertions;

using DecisioningManifestMetadata = ArchLucid.Core.Manifest.Sections.ManifestMetadata;

namespace ArchLucid.Application.Tests.Orchestration;

/// <summary>
///     <see cref="AuthorityRunOrchestrator" /> unit tests (commit vs rollback, sync vs queued modes).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AuthorityRunOrchestratorTests
{
    [Fact]
    public async Task ExecuteAsync_pre_allocated_async_stub_applies_create_time_pins_before_pipeline_stages()
    {
        Guid runId = Guid.Parse("98df7a67-ad74-41b6-9090-1a094e977870");
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"),
            WorkspaceId = Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"),
            ProjectId = Guid.Parse("a3a3a3a3-a3a3-a3a3-a3a3-a3a3a3a3a3a3"),
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        RunRecord admittedStub = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "CustomerWebApp",
            Description = "Greenfield customer-facing web application with authenticated APIs.",
            LegacyRunStatus = nameof(ArchitectureRunStatus.Created),
            StructuralExecutionMode = StructuralExecutionMode.Simulator,
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
        };

        Mock<IRunRepository> runRepo = new();
        runRepo
            .Setup(x => x.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(admittedStub);
        runRepo.Setup(x => x.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);
        StubRunRepositoryListByProjectEmpty(runRepo);

        List<string> stageOrder = [];
        Mock<IExecuteTimeCareerPostureCaptureService> posture = new(MockBehavior.Strict);
        DateTime capturedUtc = new(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        posture.Setup(x => x.TryCaptureOnHeaderAsync(admittedStub, It.IsAny<CancellationToken>()))
            .Callback<RunRecord, CancellationToken>((header, _) =>
            {
                header.GoldenManifestId.Should().BeNull();
                header.WorkingCareerRehearsalDoor = WorkingCareerRehearsalDoorValues.Rehearsal;
                header.ExecutePostureCapturedUtc = capturedUtc;
                stageOrder.Add("capture_posture");
            })
            .ReturnsAsync(true);
        runRepo.Setup(x => x.UpdateAsync(admittedStub, It.IsAny<CancellationToken>(), null, null))
            .Callback<RunRecord, CancellationToken, IDbConnection?, IDbTransaction?>((header, _, _, _) =>
            {
                if (header.GoldenManifestId is null && header.ExecutePostureCapturedUtc == capturedUtc)
                    stageOrder.Add("persist_posture");
            })
            .Returns(Task.CompletedTask);
        Mock<IRunCreatePinOrchestrator> pinOrchestrator = new();
        pinOrchestrator
            .Setup(x => x.ApplyCreateTimePinsAsync(
                It.IsAny<RunRecord>(),
                It.IsAny<ScopeContext>(),
                It.IsAny<ArchitectureRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<RunRecord, ScopeContext, ArchitectureRequest, CancellationToken>((header, _, _, _) =>
            {
                header.PinnedPolicyPackIdsJson = "[]";
                header.PinnedPolicyPackIdsHashSha256 = [0xAB];
                stageOrder.Add("apply_pins");
            })
            .Returns(Task.CompletedTask);

        Guid contextSnapshotId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .Callback<AuthorityPipelineContext, CancellationToken>((ctx, _) =>
            {
                stageOrder.Add("pipeline_stages");
                ctx.ContextSnapshot = new ContextSnapshot
                {
                    SnapshotId = contextSnapshotId,
                    RunId = ctx.Run.RunId,
                    ProjectId = ctx.Request.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                };
                ctx.FindingsSnapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = findingsId,
                    RunId = ctx.Run.RunId,
                    ContextSnapshotId = contextSnapshotId,
                    GraphSnapshotId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                };
                ctx.Trace = RuleAuditTraceDto.From(new RuleAuditTracePayload
                {
                    TenantId = ctx.Scope.TenantId,
                    WorkspaceId = ctx.Scope.WorkspaceId,
                    ProjectId = ctx.Scope.ProjectId,
                    DecisionTraceId = traceId,
                    RunId = ctx.Run.RunId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    RuleSetId = "rs",
                    RuleSetVersion = "1",
                    RuleSetHash = "h",
                });
                ctx.Manifest = NewMinimalManifest(
                    ctx.Scope,
                    ctx.Run.RunId,
                    contextSnapshotId,
                    Guid.NewGuid(),
                    findingsId,
                    traceId,
                    manifestId);
            })
            .Returns(Task.CompletedTask);

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        retrievalOutbox.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance,
            pinOrchestrator.Object,
            posture.Object);

        ContextIngestionRequest request = new()
        {
            RunId = runId,
            ProjectId = "CustomerWebApp",
            Description = "Greenfield customer-facing web application with authenticated APIs.",
            EffectiveModelAliasId = AgentModelAliasIds.StandardGeneral,
        };

        RunRecord result = await sut.ExecuteAsync(request, CancellationToken.None);

        result.RunId.Should().Be(runId);
        stageOrder.Should().ContainInOrder("apply_pins", "capture_posture", "persist_posture", "pipeline_stages");
        posture.Verify(x => x.TryCaptureOnHeaderAsync(admittedStub, It.IsAny<CancellationToken>()), Times.Once);
        pinOrchestrator.Verify(
            x => x.ApplyCreateTimePinsAsync(
                admittedStub,
                scope,
                It.Is<ArchitectureRequest>(r => r.SystemName == "CustomerWebApp"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        runRepo.Verify(
            x => x.UpdateAsync(admittedStub, It.IsAny<CancellationToken>(), null, null),
            Times.AtLeastOnce);
        admittedStub.EngineProvenanceJson.Should().NotBeNullOrWhiteSpace(
            "engine provenance must be persisted before pipeline stages persist GoldenManifestId");
    }

    [SkippableFact]
    public async Task ExecuteAsync_sync_mode_commits_and_enqueues_retrieval()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"),
            WorkspaceId = Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"),
            ProjectId = Guid.Parse("a3a3a3a3-a3a3-a3a3-a3a3-a3a3a3a3a3a3")
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);
        runRepo.Setup(x => x.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        StubRunRepositoryListByProjectEmpty(runRepo);

        Guid contextSnapshotId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .Callback<AuthorityPipelineContext, CancellationToken>((ctx, _) =>
            {
                ctx.Run.EngineProvenanceJson.Should().NotBeNullOrWhiteSpace(
                    "engine provenance must already be on the run before stages persist GoldenManifestId");

                ctx.ContextSnapshot = new ContextSnapshot
                {
                    SnapshotId = contextSnapshotId,
                    RunId = ctx.Run.RunId,
                    ProjectId = ctx.Request.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.FindingsSnapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = findingsId,
                    RunId = ctx.Run.RunId,
                    ContextSnapshotId = contextSnapshotId,
                    GraphSnapshotId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.Trace = RuleAuditTraceDto.From(new RuleAuditTracePayload
                {
                    TenantId = ctx.Scope.TenantId,
                    WorkspaceId = ctx.Scope.WorkspaceId,
                    ProjectId = ctx.Scope.ProjectId,
                    DecisionTraceId = traceId,
                    RunId = ctx.Run.RunId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    RuleSetId = "rs",
                    RuleSetVersion = "1",
                    RuleSetHash = "h"
                });

                ctx.Manifest = NewMinimalManifest(
                    ctx.Scope,
                    ctx.Run.RunId,
                    contextSnapshotId,
                    Guid.NewGuid(),
                    findingsId,
                    traceId,
                    manifestId);
            })
            .Returns(Task.CompletedTask);

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        retrievalOutbox.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "proj-orchestrator-test",
            Description = "d",
            EffectiveModelAliasId = AgentModelAliasIds.StandardGeneral
        };

        RunRecord result = await sut.ExecuteAsync(request, CancellationToken.None);

        result.ProjectId.Should().Be(request.ProjectId);
        // Inline path commits run header, then finalizes on a second unit-of-work scope.
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        workRepo.Verify(
            x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        retrievalOutbox.Verify(
            x => x.EnqueueAsync(result.RunId, scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                It.IsAny<CancellationToken>()),
            Times.Once);
        integrationOutbox.Verify(
            x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        integrationEvents.Verify(
            x => x.PublishAsync(
                IntegrationEventTypes.AuthorityRunCompletedV1,
                It.IsAny<ReadOnlyMemory<byte>>(),
                $"{result.RunId:D}:{IntegrationEventTypes.AuthorityRunCompletedV1}",
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            x => x.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.RunStarted
                    && e.RunId == result.RunId
                    && JsonDocument.Parse(e.DataJson).RootElement.GetProperty("queued").GetBoolean() == false),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            x => x.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunCompleted),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task ExecuteAsync_with_transactional_integration_outbox_enqueues_sql_and_skips_immediate_publish()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("b1b1b1b1-b1b1-b1b1-b1b1-b1b1b1b1b1b1"),
            WorkspaceId = Guid.Parse("b2b2b2b2-b2b2-b2b2-b2b2-b2b2b2b2b2b2"),
            ProjectId = Guid.Parse("b3b3b3b3-b3b3-b3b3-b3b3-b3b3b3b3b3b3")
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);
        runRepo.Setup(x => x.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        StubRunRepositoryListByProjectEmpty(runRepo);

        Guid contextSnapshotId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .Callback<AuthorityPipelineContext, CancellationToken>((ctx, _) =>
            {
                ctx.Run.EngineProvenanceJson.Should().NotBeNullOrWhiteSpace(
                    "engine provenance must already be on the run before stages persist GoldenManifestId");

                ctx.ContextSnapshot = new ContextSnapshot
                {
                    SnapshotId = contextSnapshotId,
                    RunId = ctx.Run.RunId,
                    ProjectId = ctx.Request.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.FindingsSnapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = findingsId,
                    RunId = ctx.Run.RunId,
                    ContextSnapshotId = contextSnapshotId,
                    GraphSnapshotId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.Trace = RuleAuditTraceDto.From(new RuleAuditTracePayload
                {
                    TenantId = ctx.Scope.TenantId,
                    WorkspaceId = ctx.Scope.WorkspaceId,
                    ProjectId = ctx.Scope.ProjectId,
                    DecisionTraceId = traceId,
                    RunId = ctx.Run.RunId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    RuleSetId = "rs",
                    RuleSetVersion = "1",
                    RuleSetHash = "h"
                });

                ctx.Manifest = NewMinimalManifest(
                    ctx.Scope,
                    ctx.Run.RunId,
                    contextSnapshotId,
                    Guid.NewGuid(),
                    findingsId,
                    traceId,
                    manifestId);
            })
            .Returns(Task.CompletedTask);

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        retrievalOutbox.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(true);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "proj-orchestrator-outbox",
            Description = "d",
            EffectiveModelAliasId = AgentModelAliasIds.StandardGeneral
        };

        RunRecord result = await sut.ExecuteAsync(request, CancellationToken.None);

        result.ProjectId.Should().Be(request.ProjectId);
        integrationOutbox.Verify(
            x => x.EnqueueAsync(
                result.RunId,
                IntegrationEventTypes.AuthorityRunCompletedV1,
                $"{result.RunId:D}:{IntegrationEventTypes.AuthorityRunCompletedV1}",
                It.IsAny<ReadOnlyMemory<byte>>(),
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                connection.Object,
                transaction.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        integrationEvents.Verify(
            x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [SkippableFact]
    public Task ExecuteAsync_queue_mode_enqueues_work_and_commits_without_running_stages() =>
        AssertQueuedHandoffAsync(callerOwnsUnitOfWork: false);

    [Fact]
    public Task ExecuteAsync_queue_mode_enlists_run_started_audit_without_committing_callers_transaction() =>
        AssertQueuedHandoffAsync(callerOwnsUnitOfWork: true);

    private static async Task AssertQueuedHandoffAsync(bool callerOwnsUnitOfWork)
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        IDbConnection connection = Mock.Of<IDbConnection>();
        IDbTransaction transaction = Mock.Of<IDbTransaction>();
        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(callerOwnsUnitOfWork);
        uow.SetupGet(x => x.Connection).Returns(connection);
        uow.SetupGet(x => x.Transaction).Returns(transaction);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(),
                callerOwnsUnitOfWork ? connection : null, callerOwnsUnitOfWork ? transaction : null))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        workRepo.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        workRepo.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                connection,
                transaction,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "q",
            Description = "d"
        };

        RunRecord result = await sut.ExecuteAsync(
            request, CancellationToken.None, "evidence-bundle", callerOwnsUnitOfWork ? uow.Object : null);

        result.ContextSnapshotId.Should().BeNull();
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), callerOwnsUnitOfWork ? Times.Never() : Times.Once());
        pipeline.Verify(
            x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()),
            Times.Never);
        retrievalOutbox.Verify(
            x => x.EnqueueAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        Func<AuditEvent, bool> isQueuedRunStarted = e =>
            e.EventType == AuditEventTypes.RunStarted
            && e.RunId == result.RunId
            && e.TenantId == scope.TenantId
            && e.WorkspaceId == scope.WorkspaceId
            && e.ProjectId == scope.ProjectId
            && JsonDocument.Parse(e.DataJson).RootElement.GetProperty("queued").GetBoolean();

        if (callerOwnsUnitOfWork)
        {
            workRepo.Verify(
                x => x.EnqueueAsync(
                    result.RunId, scope.TenantId, scope.WorkspaceId, scope.ProjectId, It.IsAny<string>(),
                    connection, transaction, It.IsAny<CancellationToken>()),
                Times.Once);
            audit.Verify(
                x => x.LogAsync(It.Is<AuditEvent>(e => isQueuedRunStarted(e)), uow.Object, It.IsAny<CancellationToken>()),
                Times.Once);
        }
        else
        {
            workRepo.Verify(
                x => x.EnqueueAsync(
                    result.RunId, scope.TenantId, scope.WorkspaceId, scope.ProjectId, It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            audit.Verify(
                x => x.LogAsync(It.Is<AuditEvent>(e => isQueuedRunStarted(e)), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        // Also reject an autonomous append in the enlisted case and any premature RunCompleted audit.
        audit.VerifyNoOtherCalls();
    }

    [SkippableFact]
    public async Task ExecuteAsync_preallocated_run_uses_admin_lookup_when_scoped_misses_and_does_not_insert()
    {
        Guid runIdGuid = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        RunRecord admittedStub = new()
        {
            RunId = runIdGuid,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "ArchLucid",
            Description = "admitted stub",
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            LegacyRunStatus = nameof(ArchitectureRunStatus.Created),
            StructuralExecutionMode = StructuralExecutionMode.Simulator
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.GetByIdAsync(scope, runIdGuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunRecord?)null);
        runRepo.Setup(x => x.GetByRunIdAdminAsync(runIdGuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(admittedStub);

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        workRepo.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            RunId = runIdGuid,
            ProjectId = "ArchLucid",
            Description = "d"
        };

        RunRecord result = await sut.ExecuteAsync(request, CancellationToken.None, "evidence-bundle");

        result.RunId.Should().Be(runIdGuid);
        runRepo.Verify(
            x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null),
            Times.Never);
        workRepo.Verify(
            x => x.EnqueueAsync(
                runIdGuid,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task CompleteQueuedAuthorityPipelineAsync_emits_run_started_with_resumed_from_queue()
    {
        Guid runIdGuid = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        RunRecord existingRun = new()
        {
            RunId = runIdGuid,
            ProjectId = "resume-proj",
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ContextSnapshotId = null,
            CreatedUtc = TimeProvider.System.UtcNowDateTime()
        };

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.GetByIdAsync(scope, runIdGuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingRun);
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);
        runRepo.Setup(x => x.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        StubRunRepositoryListByProjectEmpty(runRepo);

        Guid contextSnapshotId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .Callback<AuthorityPipelineContext, CancellationToken>((ctx, _) =>
            {
                ctx.Run.EngineProvenanceJson.Should().NotBeNullOrWhiteSpace(
                    "engine provenance must already be on the run before stages persist GoldenManifestId");

                ctx.ContextSnapshot = new ContextSnapshot
                {
                    SnapshotId = contextSnapshotId,
                    RunId = ctx.Run.RunId,
                    ProjectId = ctx.Request.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.FindingsSnapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = findingsId,
                    RunId = ctx.Run.RunId,
                    ContextSnapshotId = contextSnapshotId,
                    GraphSnapshotId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                };

                ctx.Trace = RuleAuditTraceDto.From(new RuleAuditTracePayload
                {
                    TenantId = ctx.Scope.TenantId,
                    WorkspaceId = ctx.Scope.WorkspaceId,
                    ProjectId = ctx.Scope.ProjectId,
                    DecisionTraceId = traceId,
                    RunId = ctx.Run.RunId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    RuleSetId = "rs",
                    RuleSetVersion = "1",
                    RuleSetHash = "h"
                });

                ctx.Manifest = NewMinimalManifest(
                    ctx.Scope,
                    ctx.Run.RunId,
                    contextSnapshotId,
                    Guid.NewGuid(),
                    findingsId,
                    traceId,
                    manifestId);
            })
            .Returns(Task.CompletedTask);

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        retrievalOutbox.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            RunId = runIdGuid,
            ProjectId = "resume-proj",
            Description = "d",
            EffectiveModelAliasId = AgentModelAliasIds.StandardGeneral
        };

        RunRecord result = await sut.CompleteQueuedAuthorityPipelineAsync(request, CancellationToken.None);

        result.RunId.Should().Be(runIdGuid);
        audit.Verify(
            x => x.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.RunStarted
                    && e.RunId == runIdGuid
                    && JsonDocument.Parse(e.DataJson).RootElement.GetProperty("queued").GetBoolean()
                    && JsonDocument.Parse(e.DataJson).RootElement.GetProperty("resumedFromQueue").GetBoolean()),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            x => x.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunCompleted),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task ExecuteAsync_when_pipeline_throws_rolls_back_without_commit()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("pipeline failed"));

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        integrationEvents
            .Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        integrationEvents
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "proj-fail"
        };

        Func<Task> act = async () => await sut.ExecuteAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("pipeline failed");

        // Run header commits before inline stages; failure rolls back the persist unit of work.
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void StubRunRepositoryListByProjectEmpty(Mock<IRunRepository> runRepo)
    {
        // Finalization calls ListByProjectAsync for previous golden run id; Moq returns null without a setup.
        runRepo.Setup(x => x.ListByProjectAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private static void StubIntegrationOutbox(Mock<IIntegrationEventOutboxRepository> mock)
    {
        mock.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mock.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IDbConnection>(),
                It.IsAny<IDbTransaction>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [SkippableFact]
    public async Task ExecuteAsync_when_pipeline_exceeds_timeout_rolls_back_and_emits_counter()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"),
            WorkspaceId = Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"),
            ProjectId = Guid.Parse("a3a3a3a3-a3a3-a3a3-a3a3-a3a3a3a3a3a3")
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        pipeline
            .Setup(x => x.ExecuteAfterRunPersistedAsync(It.IsAny<AuthorityPipelineContext>(),
                It.IsAny<CancellationToken>()))
            .Returns<AuthorityPipelineContext, CancellationToken>((_, ct) => Task.Delay(Timeout.Infinite, ct));

        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        Mock<IOptionsMonitor<AuthorityPipelineOptions>> pipelineOpts = new();
        pipelineOpts.Setup(m => m.CurrentValue)
            .Returns(new AuthorityPipelineOptions { PipelineTimeout = TimeSpan.FromMilliseconds(200) });

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            pipelineOpts.Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "proj-timeout",
            Description = "d"
        };

        Func<Task> act = () => sut.ExecuteAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<OperationCanceledException>();

        // Run header commits before stages; timeout rolls back the persist unit of work.
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [SkippableFact]
    public async Task ExecuteAsync_retries_transient_sql_error_when_persisting_run()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"),
            WorkspaceId = Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"),
            ProjectId = Guid.Parse("a3a3a3a3-a3a3-a3a3-a3a3-a3a3a3a3a3a3")
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);

        Mock<IArchLucidUnitOfWork> uow = new();
        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(false);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        int saveAttempts = 0;
        Mock<IRunRepository> runRepo = new();
        runRepo.Setup(x => x.SaveAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(() =>
            {
                saveAttempts++;

                if (saveAttempts == 1)
                    throw SqlExceptionTestFactory.Create(1205);

                return Task.CompletedTask;
            });

        Mock<IAuthorityPipelineStagesExecutor> pipeline = new();
        Mock<IRetrievalIndexingOutboxRepository> retrievalOutbox = new();
        Mock<IAuthorityPipelineWorkRepository> workRepo = new();
        workRepo.Setup(x => x.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAsyncAuthorityPipelineModeResolver> modeResolver = new();
        modeResolver
            .Setup(x => x.ShouldQueueContextAndGraphStagesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IAuditService> audit = new();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IIntegrationEventPublisher> integrationEvents = new();
        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        StubIntegrationOutbox(integrationOutbox);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationEventOpts =
            CreateIntegrationEventsOptionsMonitor(false);

        AuthorityRunOrchestrator sut = CreateOrchestrator(
            uowFactory.Object,
            scopeProvider.Object,
            audit.Object,
            runRepo.Object,
            pipeline.Object,
            retrievalOutbox.Object,
            workRepo.Object,
            modeResolver.Object,
            integrationEvents.Object,
            integrationOutbox.Object,
            integrationEventOpts.Object,
            CreatePipelineOptionsMonitor().Object,
            CreatePublicSiteOptionsMonitor().Object,
            CreateUnlimitedTenantConcurrencyGate(),
            NullLogger<AuthorityRunOrchestrator>.Instance);

        ContextIngestionRequest request = new()
        {
            ProjectId = "proj-retry",
            Description = "retry test"
        };

        RunRecord result = await sut.ExecuteAsync(request, CancellationToken.None, "evidence-bundle-1");

        saveAttempts.Should().Be(2);
        result.RunId.Should().NotBe(Guid.Empty);
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ITenantAuthorityPipelineConcurrencyGate CreateUnlimitedTenantConcurrencyGate()
    {
        Mock<ITenantAuthorityPipelineConcurrencyGate> gate = new();

        gate.Setup(g => g.AcquireExecutionSlotAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))

            .ReturnsAsync(NoTenantAuthorityPipelineConcurrencyGate.DisabledLease);


        return gate.Object;
    }


    private static Mock<IOptionsMonitor<PublicSiteOptions>> CreatePublicSiteOptionsMonitor()
    {
        Mock<IOptionsMonitor<PublicSiteOptions>> mock = new();
        mock.Setup(m => m.CurrentValue).Returns(new PublicSiteOptions { BaseUrl = "https://archlucid.net" });

        return mock;
    }

    private static Mock<IOptionsMonitor<IntegrationEventsOptions>> CreateIntegrationEventsOptionsMonitor(
        bool transactionalOutboxEnabled)
    {
        Mock<IOptionsMonitor<IntegrationEventsOptions>> mock = new();
        mock.Setup(m => m.CurrentValue)
            .Returns(new IntegrationEventsOptions { TransactionalOutboxEnabled = transactionalOutboxEnabled });

        return mock;
    }

    private static Mock<IOptionsMonitor<AuthorityPipelineOptions>> CreatePipelineOptionsMonitor()
    {
        Mock<IOptionsMonitor<AuthorityPipelineOptions>> mock = new();
        mock.Setup(m => m.CurrentValue)
            .Returns(new AuthorityPipelineOptions { PipelineTimeout = TimeSpan.FromHours(1) });

        return mock;
    }

    private static AuthorityRunOrchestrator CreateOrchestrator(
        IArchLucidUnitOfWorkFactory uowFactory,
        IScopeContextProvider scopeProvider,
        IAuditService audit,
        IRunRepository runRepo,
        IAuthorityPipelineStagesExecutor pipeline,
        IRetrievalIndexingOutboxRepository retrievalOutbox,
        IAuthorityPipelineWorkRepository workRepo,
        IAsyncAuthorityPipelineModeResolver modeResolver,
        IIntegrationEventPublisher integrationEvents,
        IIntegrationEventOutboxRepository integrationOutbox,
        IOptionsMonitor<IntegrationEventsOptions> integrationEventOpts,
        IOptionsMonitor<AuthorityPipelineOptions> pipelineOpts,
        IOptionsMonitor<PublicSiteOptions> publicSiteOpts,
        ITenantAuthorityPipelineConcurrencyGate tenantConcurrencyGate,
        ILogger<AuthorityRunOrchestrator> logger,
        IRunCreatePinOrchestrator? runCreatePinOrchestrator = null,
        IExecuteTimeCareerPostureCaptureService? careerPostureCaptureService = null)
    {
        InlineAuthorityPipelineStagesExecutionDriver driver = new(pipeline);
        AuthorityCommittedPipelineFinalizer finalizer = new(
            runRepo,
            retrievalOutbox,
            integrationEvents,
            integrationOutbox,
            integrationEventOpts,
            publicSiteOpts,
            NonCachingGraphSnapshotProjectionCache.Instance,
            SealedManifestHashTestSupport.CreateAuthorityQueryServiceForAnyRun(),
            SealedManifestHashTestSupport.CreateManifestHashService(),
            audit,
            NullLogger<AuthorityCommittedPipelineFinalizer>.Instance);

        return new AuthorityRunOrchestrator(
            uowFactory,
            scopeProvider,
            audit,
            runRepo,
            driver,
            finalizer,
            workRepo,
            modeResolver,
            pipelineOpts,
            tenantConcurrencyGate,
            new RunStateTransitionService(),
            new EmptyAgentModelAliasRegistryStub(),
            runCreatePinOrchestrator ?? Mock.Of<IRunCreatePinOrchestrator>(),
            careerPostureCaptureService ?? Mock.Of<IExecuteTimeCareerPostureCaptureService>(),
            logger);
    }

    private sealed class EmptyAgentModelAliasRegistryStub : IAgentModelAliasRegistry
    {
        public IReadOnlyCollection<AgentModelAliasRegistryEntry> ListEntries() => [];

        public AgentModelAliasRegistryEntry GetRequired(string aliasId) =>
            throw new KeyNotFoundException(aliasId);

        public bool TryGet(string aliasId, out AgentModelAliasRegistryEntry? entry)
        {
            if (!string.Equals(aliasId, AgentModelAliasIds.StandardGeneral, StringComparison.OrdinalIgnoreCase))
            {
                entry = null;

                return false;
            }

            entry = new AgentModelAliasRegistryEntry
            {
                AliasId = AgentModelAliasIds.StandardGeneral,
                ProviderConnectionKind = "azure-openai",
                DeploymentName = "test-deployment",
                CapabilityTags = [],
                ApprovedTaskTypes = [],
            };

            return true;
        }

        public string ResolveAliasIdForTier(LlmModelTier tier) => AgentModelAliasIds.StandardGeneral;
    }

    private static ManifestDocument NewMinimalManifest(
        ScopeContext scope,
        Guid runId,
        Guid contextId,
        Guid graphId,
        Guid findingsId,
        Guid traceId,
        Guid manifestId)
    {
        return new ManifestDocument
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            ManifestId = manifestId,
            RunId = runId,
            ContextSnapshotId = contextId,
            GraphSnapshotId = graphId,
            FindingsSnapshotId = findingsId,
            DecisionTraceId = traceId,
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            ManifestHash = "pending",
            RuleSetId = "rs",
            RuleSetVersion = "1",
            RuleSetHash = "rsh",
            Metadata = new DecisioningManifestMetadata { Name = "orch-test" },
            Requirements = new RequirementsCoverageSection(),
            Topology = new TopologySection(),
            Security = new SecuritySection(),
            Compliance = new ComplianceSection(),
            Cost = new CostSection(),
            Constraints = new ConstraintSection(),
            UnresolvedIssues = new UnresolvedIssuesSection(),
            Assumptions = [],
            Warnings = [],
            Provenance = new ManifestProvenance(),
            Decisions = []
        };
    }
}
