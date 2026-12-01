using System.Diagnostics;

using ArchLucid.Application.Provenance;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Coordination.Projection;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Coordination.Projection;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Composition.Tests.Coordination;

[Trait("Suite", "Core")]
public sealed class PostCommitProjectionOutboxProcessorTests
{
    [Fact]
    public async Task ProcessPendingBatchAsync_marks_processed_when_run_detail_no_longer_found()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                    RunId = runId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => Mock.Of<IRunRepository>());
        services.AddScoped(_ => Mock.Of<IAuditService>());
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        outbox.Verify(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>()), Times.Once);
        outbox.Verify(
            o => o.RecordBackoffAfterProcessingFailureAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_sets_tenant_workspace_activity_tags()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        List<Activity> stopped = [];

        using ActivityListener listener = new();
        listener.ShouldListenTo = s => s.Name == ArchLucidMeterNames.AuthorityRunActivitySource;
        listener.Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded;
        listener.ActivityStopped = activity =>
        {
            if (string.Equals(activity.GetTagItem("archlucid.outbox_id") as string, outboxId.ToString("D"),
                    StringComparison.Ordinal))
                stopped.Add(activity);
        };
        ActivitySource.AddActivityListener(listener);

        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                    RunId = runId,
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => Mock.Of<IRunRepository>());
        services.AddScoped(_ => Mock.Of<IAuditService>());
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        stopped.Should().ContainSingle();
        stopped[0].GetTagItem(ActivityScopeTags.TenantIdTag).Should().Be(tenantId.ToString("D"));
        stopped[0].GetTagItem(ActivityScopeTags.WorkspaceIdTag).Should().Be(workspaceId.ToString("D"));
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_pushes_ambient_scope_before_exhaustion_dead_letter_audit()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid entryTenantId = Guid.NewGuid();
        Guid entryWorkspaceId = Guid.NewGuid();
        Guid entryProjectId = Guid.NewGuid();
        AuditEvent? capturedAudit = null;

        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = "UnknownWorkType",
                    RunId = runId,
                    TenantId = entryTenantId,
                    WorkspaceId = entryWorkspaceId,
                    ProjectId = entryProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    AttemptCount = 47
                }
            ]);
        outbox
            .Setup(o => o.RecordDeadLetterAsync(outboxId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuditRepository> auditRepository = new();
        auditRepository
            .Setup(r => r.AppendAsync(
                It.IsAny<AuditEvent>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<System.Data.IDbConnection>(),
                It.IsAny<System.Data.IDbTransaction>()))
            .Callback<AuditEvent, CancellationToken, System.Data.IDbConnection?, System.Data.IDbTransaction?>(
                (auditEvent, _, _, _) => capturedAudit = auditEvent)
            .Returns(Task.CompletedTask);

        HttpContextAccessor httpContextAccessor = new();
        HttpScopeContextProvider scopeProvider = new(httpContextAccessor);
        AuditService auditService = new(auditRepository.Object, httpContextAccessor, scopeProvider);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped<IAuditService>(_ => auditService);
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessorOptions options = new() { MaxAttemptsBeforeDeadLetter = 48 };
        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        capturedAudit.Should().NotBeNull();
        capturedAudit!.TenantId.Should().Be(entryTenantId, "retry-exhaustion dead-letter audit must follow outbox entry ambient scope, not dev-default {0}", ScopeIds.DefaultTenant);
        capturedAudit.WorkspaceId.Should().Be(entryWorkspaceId);
        capturedAudit.ProjectId.Should().Be(entryProjectId);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_dead_letters_on_unknown_work_type()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = "UnknownWorkType",
                    RunId = runId,
                    TenantId = Guid.NewGuid(),
                    WorkspaceId = Guid.NewGuid(),
                    ProjectId = Guid.NewGuid(),
                    CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                    AttemptCount = 47
                }
            ]);
        outbox
            .Setup(o => o.RecordDeadLetterAsync(outboxId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => audit.Object);
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessorOptions options = new() { MaxAttemptsBeforeDeadLetter = 48 };
        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        outbox.Verify(
            o => o.RecordDeadLetterAsync(outboxId, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.PostCommitProjectionDeadLettered && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
        outbox.Verify(o => o.MarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_creates_isolated_scope_per_dequeued_entry()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        List<PostCommitProjectionOutboxEntry> entries =
        [
            new()
            {
                OutboxId = Guid.NewGuid(),
                WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime()
            },
            new()
            {
                OutboxId = Guid.NewGuid(),
                WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime()
            },
            new()
            {
                OutboxId = Guid.NewGuid(),
                WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                RunId = runId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime()
            },
        ];

        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
        outbox
            .Setup(o => o.MarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(q => q.GetRunDetailForCommittedProjectionAsync(
                It.IsAny<ScopeContext>(), It.IsAny<RunRecord>(), It.IsAny<ManifestDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);
        ManifestDocument manifest = ScopedManifest(runId, scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => authorityQuery.Object);
        services.AddScoped(_ => Mock.Of<IAuditService>());
        RegisterBinding(services, authorityQuery, manifest);
        ServiceProvider provider = services.BuildServiceProvider();

        int scopeCreates = 0;
        Mock<IServiceScopeFactory> scopeFactory = new();
        scopeFactory.Setup(f => f.CreateScope()).Returns(() =>
        {
            Interlocked.Increment(ref scopeCreates);
            Mock<IServiceScope> entryScope = new();
            entryScope.Setup(s => s.ServiceProvider).Returns(provider);
            entryScope.Setup(s => s.Dispose());
            return entryScope.Object;
        });

        PostCommitProjectionOutboxProcessor sut = new(
            scopeFactory.Object,
            Options.Create(new PostCommitProjectionOutboxProcessorOptions { MaxConcurrentBatchEntries = 3 }),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        scopeCreates.Should().BeGreaterThanOrEqualTo(entries.Count + 1);
        outbox.Verify(o => o.MarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Exactly(entries.Count));
    }

    [Theory]
    [InlineData("matching", true)]
    [InlineData("other-workspace", false)]
    [InlineData("other-project", false)]
    public async Task ProcessPendingBatchAsync_checks_drain_scope_before_decision_node_evidence_reads(string scopeCase, bool allowed)
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.DecisionEngineV2NodeMaterialization,
                    RunId = runId,
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = projectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IDecisionEngineV2NodeMaterializer> materializer = new();
        materializer
            .Setup(m => m.MaterializeForCommittedRunAsync(It.IsAny<ScopeContext>(), It.Is<RunRecord>(r => r.RunId == runId), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => materializer.Object);
        services.AddScoped(_ => Mock.Of<IAuditService>());
        Mock<IAuthorityQueryService> authorityQuery = new(MockBehavior.Strict);
        services.AddScoped(_ => authorityQuery.Object);
        RegisterBinding(services, authorityQuery, ScopedManifest(runId, tenantId, workspaceId, projectId));
        using ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        using IDisposable drain = AmbientScopeContext.Push(new ScopeContext
        {
            TenantId = tenantId,
            WorkspaceId = scopeCase == "other-workspace" ? Guid.NewGuid() : workspaceId,
            ProjectId = scopeCase == "other-project" ? Guid.NewGuid() : projectId,
        });
        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        Mock<IRunRepository> committedRuns = Mock.Get(provider.GetRequiredService<IRunRepository>());
        if (!allowed)
        {
            committedRuns.VerifyNoOtherCalls();
            authorityQuery.VerifyNoOtherCalls();
            materializer.VerifyNoOtherCalls();
        }
        else
        {
            committedRuns.Verify(r => r.GetByIdIncludingArchivedAsync(
                It.Is<ScopeContext>(s => s.TenantId == tenantId && s.WorkspaceId == workspaceId && s.ProjectId == projectId),
                runId, It.IsAny<CancellationToken>()), Times.Once);
            authorityQuery.Verify(q => q.GetManifestForSummaryVerificationAsync(
                It.Is<ScopeContext>(s => s.TenantId == tenantId && s.WorkspaceId == workspaceId && s.ProjectId == projectId),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
            materializer.Verify(m => m.MaterializeForCommittedRunAsync(
                It.Is<ScopeContext>(s => s.TenantId == tenantId && s.WorkspaceId == workspaceId && s.ProjectId == projectId),
                It.Is<RunRecord>(r => r.RunId == runId), It.IsAny<CancellationToken>()), Times.Once);
        }
        outbox.Verify(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_benign_skips_provenance_materialization_when_run_detail_and_manifest_compare_golden_manifests_disagree()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        ManifestDocument compareManifest = ScopedManifest(runId, tenantId, workspaceId, projectId);
        ManifestDocument runDetailManifest = CoordinationOutboxSealedManifestHashGuardTestSupport.CreateGoldenManifest(
            runId,
            manifestHash: "stale-run-detail-manifest-hash");

        RunDetailDto detail = new()
        {
            Run = RetrievalIndexingBindingTestSupport.CreateCommittedRun(compareManifest),
            GoldenManifest = runDetailManifest,
            GraphSnapshot = new GraphSnapshot
            {
                GraphSnapshotId = Guid.NewGuid(),
                ContextSnapshotId = Guid.NewGuid(),
                RunId = runId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
            FindingsSnapshot = new FindingsSnapshot { FindingsSnapshotId = Guid.NewGuid(), RunId = runId, Findings = [] },
            AuthorityTrace = RuleAuditTraceDto.From(new RuleAuditTracePayload()),
        };

        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                    RunId = runId,
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = projectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(q => q.GetRunDetailForCommittedProjectionAsync(
                It.IsAny<ScopeContext>(), It.IsAny<RunRecord>(), It.IsAny<ManifestDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        Mock<IProvenanceGraphAccessService> provenanceGraphAccess = new();

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => authorityQuery.Object);
        services.AddScoped(_ => provenanceGraphAccess.Object);
        services.AddScoped(_ => Mock.Of<IAuditService>());
        compareManifest.GraphSnapshotId = detail.GraphSnapshot!.GraphSnapshotId;
        compareManifest.FindingsSnapshotId = detail.FindingsSnapshot!.FindingsSnapshotId;
        detail.Run.GraphSnapshotId = compareManifest.GraphSnapshotId;
        detail.Run.FindingsSnapshotId = compareManifest.FindingsSnapshotId;
        RegisterBinding(services, authorityQuery, compareManifest);
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            NullLogger<PostCommitProjectionOutboxProcessor>.Instance);

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        outbox.Verify(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>()), Times.Once);
        provenanceGraphAccess.Verify(
            p => p.TryMaterializeSnapshotAsync(It.IsAny<ScopeContext>(), It.IsAny<RunDetailDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_does_not_schedule_retry_after_missing_run_skip_warning_log_failure()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                    RunId = runId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        outbox
            .Setup(o => o.RecordBackoffAfterProcessingFailureAsync(
                outboxId,
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => Mock.Of<IRunRepository>());
        services.AddScoped(_ => Mock.Of<IAuditService>());
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            new ThrowingWarningLogger<PostCommitProjectionOutboxProcessor>());

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        outbox.Verify(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>()), Times.Once);
        outbox.Verify(
            o => o.RecordBackoffAfterProcessingFailureAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessPendingBatchAsync_does_not_schedule_retry_after_benign_skip_debug_log_failure()
    {
        Guid outboxId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        ManifestDocument compareManifest = ScopedManifest(runId, tenantId, workspaceId, projectId);
        ManifestDocument runDetailManifest = CoordinationOutboxSealedManifestHashGuardTestSupport.CreateGoldenManifest(
            runId,
            manifestHash: "stale-run-detail-manifest-hash");

        RunDetailDto detail = new()
        {
            Run = RetrievalIndexingBindingTestSupport.CreateCommittedRun(compareManifest),
            GoldenManifest = runDetailManifest,
            GraphSnapshot = new GraphSnapshot
            {
                GraphSnapshotId = Guid.NewGuid(),
                ContextSnapshotId = Guid.NewGuid(),
                RunId = runId,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
            FindingsSnapshot = new FindingsSnapshot { FindingsSnapshotId = Guid.NewGuid(), RunId = runId, Findings = [] },
            AuthorityTrace = RuleAuditTraceDto.From(new RuleAuditTracePayload()),
        };

        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(o => o.DequeuePendingAsync(25, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PostCommitProjectionOutboxEntry
                {
                    OutboxId = outboxId,
                    WorkType = PostCommitProjectionWorkTypes.ProvenanceSnapshotMaterialization,
                    RunId = runId,
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = projectId,
                    CreatedUtc = TimeProvider.System.UtcNowDateTime()
                }
            ]);
        outbox.Setup(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        outbox
            .Setup(o => o.RecordBackoffAfterProcessingFailureAsync(
                outboxId,
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(q => q.GetRunDetailForCommittedProjectionAsync(
                It.IsAny<ScopeContext>(), It.IsAny<RunRecord>(), It.IsAny<ManifestDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        ServiceCollection services = [];
        services.AddScoped(_ => outbox.Object);
        services.AddScoped(_ => authorityQuery.Object);
        services.AddScoped(_ => Mock.Of<IProvenanceGraphAccessService>());
        services.AddScoped(_ => Mock.Of<IAuditService>());
        compareManifest.GraphSnapshotId = detail.GraphSnapshot!.GraphSnapshotId;
        compareManifest.FindingsSnapshotId = detail.FindingsSnapshot!.FindingsSnapshotId;
        detail.Run.GraphSnapshotId = compareManifest.GraphSnapshotId;
        detail.Run.FindingsSnapshotId = compareManifest.FindingsSnapshotId;
        RegisterBinding(services, authorityQuery, compareManifest);
        ServiceProvider provider = services.BuildServiceProvider();

        PostCommitProjectionOutboxProcessor sut = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PostCommitProjectionOutboxProcessorOptions()),
            TimeProvider.System,
            new ThrowingDebugLogger<PostCommitProjectionOutboxProcessor>());

        await sut.ProcessPendingBatchAsync(CancellationToken.None);

        outbox.Verify(o => o.MarkProcessedAsync(outboxId, It.IsAny<CancellationToken>()), Times.Once);
        outbox.Verify(
            o => o.RecordBackoffAfterProcessingFailureAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static ManifestDocument ScopedManifest(Guid runId, Guid tenantId, Guid workspaceId, Guid projectId)
    {
        ManifestDocument manifest = CoordinationOutboxSealedManifestHashGuardTestSupport.CreateGoldenManifest(runId);
        manifest.TenantId = tenantId;
        manifest.WorkspaceId = workspaceId;
        manifest.ProjectId = projectId;
        return manifest;
    }

    private static void RegisterBinding(
        ServiceCollection services, Mock<IAuthorityQueryService> query, ManifestDocument manifest)
    {
        RetrievalIndexingBindingTestSupport.RegisterCommittedRun(services, manifest);
        RetrievalIndexingBindingTestSupport.SetupManifest(query, manifest);
        CoordinationOutboxSealedManifestHashGuardTestSupport.RegisterManifestHashService(services);
    }

    private sealed class ThrowingWarningLogger<T> : ILogger<T>
    {
        private sealed class NullScope : IDisposable
        {
            public void Dispose()
            {
            }
        }

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => new NullScope();

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                throw new InvalidOperationException("log sink unavailable");
            }
        }
    }

    private sealed class ThrowingDebugLogger<T> : ILogger<T>
    {
        private sealed class NullScope : IDisposable
        {
            public void Dispose()
            {
            }
        }

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => new NullScope();

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Debug;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Debug)
            {
                throw new InvalidOperationException("log sink unavailable");
            }
        }
    }
}
