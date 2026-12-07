using ArchLucid.Application.Authority;
using ArchLucid.Application.Common;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Commit;
using ArchLucid.Application.Runs.Sample;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Contracts.Persistence.Artifacts;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Identity;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.UserPreferences;
using ArchLucid.Decisioning.DecisionTraces;
using ArchLucid.Persistence.Coordination.Projection;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using Cm = ArchLucid.Contracts.Manifest;
using DecisionTraceDto = ArchLucid.Contracts.Persistence.DecisionTraces.DecisionTraceDto;

namespace ArchLucid.Application.Tests.Runs.Orchestration.Commit;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AuthorityCommitPersistenceStageTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task FinalizeAndCompleteAsync_when_working_desk_chain_audit_fails_does_not_record_baseline_or_return_result()
    {
        Guid runGuid = Guid.Parse("dddddddddddddddddddddddddddddddd");
        string runId = runGuid.ToString("N");
        string actor = "working-architect";
        string actorId = "jwt:tenant:oid-working";
        ManifestDocument persistedManifest = CreatePersistedManifest(runGuid);
        AuthorityCommitDecisionMaterializationResult materialization = CreateMaterialization(runGuid, persistedManifest);
        Mock<IBaselineMutationAuditService> baselineAudit = new();
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit down"));
        Mock<IUserWorkspaceModeReader> workspaceModeReader = new();
        workspaceModeReader
            .Setup(reader => reader.IsWorkingDeskAsync(actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        workspaceModeReader
            .Setup(reader => reader.IsWorkingDeskAsync(actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Mock<IManifestFinalizationService> finalizationService = new();
        // Chain Required audit is owned by finalization when EmitAuthorityCommittedChainRequiredAudit is set.
        finalizationService
            .Setup(service => service.FinalizeAsync(
                It.Is<ManifestFinalizationRequest>(request => request.EmitAuthorityCommittedChainRequiredAudit),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DurableAuditWriteFailedException(
                "AuthorityCommittedChainPersisted:authority-career-commit",
                new InvalidOperationException("audit down")));
        AuthorityCommitPersistenceStage sut = CreateSut(
            finalizationService.Object,
            baselineAudit.Object,
            auditService.Object,
            workspaceModeReader.Object);

        Func<Task> act = () => sut.FinalizeAndCompleteAsync(
            new ArchitectureRun { RunId = runId, RequestId = "req-1", Status = ArchitectureRunStatus.ReadyForCommit },
            runId,
            runGuid,
            CreateRunRecord(runGuid),
            new ArchitectureRequest { RequestId = "req-1" },
            actor,
            actorId,
            new ReadyForCommitRun(new RunId(runGuid)),
            materialization,
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Contain("AuthorityCommittedChainPersisted");
        baselineAudit.Verify(
            service => service.RecordAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        // Stage keys Working desk off canonical actorId before FinalizeAsync (not display-name actor).
        workspaceModeReader.Verify(
            reader => reader.IsWorkingDeskAsync(actorId, It.IsAny<CancellationToken>()),
            Times.Once);
        workspaceModeReader.Verify(
            reader => reader.IsWorkingDeskAsync(It.Is<string>(id => id != actorId), It.IsAny<CancellationToken>()),
            Times.Never);
        finalizationService.Verify(
            service => service.FinalizeAsync(
                It.Is<ManifestFinalizationRequest>(request => request.EmitAuthorityCommittedChainRequiredAudit),
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task FinalizeAndCompleteAsync_skips_required_chain_audit_when_only_display_name_looks_working()
    {
        Guid runGuid = Guid.Parse("eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee");
        string runId = runGuid.ToString("N");
        string actor = "working-architect";
        string actorId = "jwt:tenant:oid-guided";
        ManifestDocument persistedManifest = CreatePersistedManifest(runGuid);
        AuthorityCommitDecisionMaterializationResult materialization = CreateMaterialization(runGuid, persistedManifest);
        Mock<IBaselineMutationAuditService> baselineAudit = new();
        baselineAudit
            .Setup(service => service.RecordAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IUserWorkspaceModeReader> workspaceModeReader = new();
        workspaceModeReader
            .Setup(reader => reader.IsWorkingDeskAsync(actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        workspaceModeReader
            .Setup(reader => reader.IsWorkingDeskAsync(actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        Mock<IManifestFinalizationService> finalizationService = new();
        finalizationService
            .Setup(service => service.FinalizeAsync(It.IsAny<ManifestFinalizationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManifestFinalizationResult(
                persistedManifest.ManifestId,
                WasIdempotentReturn: false,
                ManifestVersion: "1.0.0",
                PersistedManifest: persistedManifest));
        AuthorityCommitPersistenceStage sut = CreateSut(
            finalizationService.Object,
            baselineAudit.Object,
            auditService.Object,
            workspaceModeReader.Object);

        CommitRunResult result = await sut.FinalizeAndCompleteAsync(
            new ArchitectureRun { RunId = runId, RequestId = "req-1", Status = ArchitectureRunStatus.ReadyForCommit },
            runId,
            runGuid,
            CreateRunRecord(runGuid),
            new ArchitectureRequest { RequestId = "req-1" },
            actor,
            actorId,
            new ReadyForCommitRun(new RunId(runGuid)),
            materialization,
            CancellationToken.None);

        result.Should().NotBeNull();
        workspaceModeReader.Verify(
            reader => reader.IsWorkingDeskAsync(actorId, It.IsAny<CancellationToken>()),
            Times.Once);
        workspaceModeReader.Verify(
            reader => reader.IsWorkingDeskAsync(It.Is<string>(id => id != actorId), It.IsAny<CancellationToken>()),
            Times.Never);
        finalizationService.Verify(
            service => service.FinalizeAsync(
                It.Is<ManifestFinalizationRequest>(request => !request.EmitAuthorityCommittedChainRequiredAudit),
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            service => service.LogAsync(
                It.Is<AuditEvent>(evt => evt.EventType == AuditEventTypes.AuthorityCommittedChainPersisted),
                It.IsAny<CancellationToken>()),
            Times.Never);
        baselineAudit.Verify(
            service => service.RecordAsync(
                AuditEventTypes.Baseline.Architecture.RunCompleted,
                actor,
                runId,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task FinalizeAndCompleteAsync_loads_artifact_bundle_using_execution_manifest_id()
    {
        Guid runGuid = Guid.Parse("dddddddddddddddddddddddddddddddd");
        string runId = runGuid.ToString("N");
        Guid pipelineManifestId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        Guid bundleId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        ManifestDocument commitManifest = CreatePersistedManifest(runGuid);
        RunRecord header = CreateRunRecord(runGuid);
        header.GoldenManifestId = pipelineManifestId;
        header.ArtifactBundleId = bundleId;

        ArtifactBundle persistedBundle = new()
        {
            TenantId = TestScope.TenantId,
            WorkspaceId = TestScope.WorkspaceId,
            ProjectId = TestScope.ProjectId,
            RunId = runGuid,
            ManifestId = pipelineManifestId,
            BundleId = bundleId,
        };
        Mock<IArtifactBundleRepository> bundles = new();
        bundles.Setup(repo => repo.GetByManifestIdAsync(
                TestScope, pipelineManifestId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(persistedBundle);
        Mock<IManifestFinalizationService> finalizer = new();
        finalizer.Setup(service => service.FinalizeAsync(
                It.IsAny<ManifestFinalizationRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("intentional stop after bundle lookup"));

        AuthorityCommitPersistenceStage sut = CreateSut(
            finalizer.Object,
            Mock.Of<IBaselineMutationAuditService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IUserWorkspaceModeReader>(),
            bundles.Object);

        Func<Task> act = () => sut.FinalizeAndCompleteAsync(
            new ArchitectureRun { RunId = runId, RequestId = "req-1", Status = ArchitectureRunStatus.ReadyForCommit },
            runId,
            runGuid,
            header,
            new ArchitectureRequest { RequestId = "req-1" },
            "test-actor",
            "jwt:test-actor-id",
            new ReadyForCommitRun(new RunId(runGuid)),
            CreateMaterialization(runGuid, commitManifest),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("intentional stop after bundle lookup");
        bundles.Verify(repo => repo.GetByManifestIdAsync(
            TestScope, pipelineManifestId, true, It.IsAny<CancellationToken>()), Times.Once);
        finalizer.Verify(service => service.FinalizeAsync(
            It.Is<ManifestFinalizationRequest>(request =>
                request.ExpectedArtifactBundleId == bundleId
                && ReferenceEquals(request.PreloadedArtifactBundle, persistedBundle)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static AuthorityCommitPersistenceStage CreateSut(
        IManifestFinalizationService finalizationService,
        IBaselineMutationAuditService baselineMutationAudit,
        IAuditService auditService,
        IUserWorkspaceModeReader userWorkspaceModeReader,
        IArtifactBundleRepository? artifactBundleRepository = null)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(provider => provider.GetCurrentScope()).Returns(TestScope);
        Mock<IPostCommitProjectionOutboxRepository> outbox = new();
        outbox
            .Setup(repository => repository.EnqueueAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new AuthorityCommitPersistenceStage(
            finalizationService,
            Mock.Of<IAuthorityCommitIdempotencyHandler>(),
            baselineMutationAudit,
            scopeProvider.Object,
            Mock.Of<ITrialFunnelCommitHook>(),
            Mock.Of<IFirstSessionLifecycleHook>(),
            new PostCommitProjectionEnqueuer(outbox.Object),
            Mock.Of<IRunRepository>(),
            Mock.Of<IAgentTaskRepository>(),
            auditService,
            Mock.Of<IRunTelemetryRepository>(),
            Mock.Of<IAuthorityCommitFailureRecorder>(),
            artifactBundleRepository ?? Mock.Of<IArtifactBundleRepository>(),
            Options.Create(new GenerateIacStubsOptions()),
            Options.Create(new RerankFindingsOptions()),
            userWorkspaceModeReader,
            NullLogger<AuthorityCommitPersistenceStage>.Instance);
    }

    private static RunRecord CreateRunRecord(Guid runGuid) =>
        new()
        {
            RunId = runGuid,
            TenantId = TestScope.TenantId,
            WorkspaceId = TestScope.WorkspaceId,
            ScopeProjectId = TestScope.ProjectId,
            ProjectId = "alpha-sys",
            ArchitectureRequestId = "req-1",
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            FindingsSnapshotId = Guid.NewGuid(),
        };

    [Fact]
    public async Task FinalizeAndCompleteAsync_rejects_whitespace_actor_identity()
    {
        Guid runGuid = Guid.Parse("ffffffffffffffffffffdddddddddddd");
        string runId = runGuid.ToString("N");
        ManifestDocument persistedManifest = CreatePersistedManifest(runGuid);
        AuthorityCommitDecisionMaterializationResult materialization = CreateMaterialization(runGuid, persistedManifest);
        AuthorityCommitPersistenceStage sut = CreateSut(
            Mock.Of<IManifestFinalizationService>(),
            Mock.Of<IBaselineMutationAuditService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IUserWorkspaceModeReader>());
        ArchitectureRun run = new() { RunId = runId, RequestId = "req-1", Status = ArchitectureRunStatus.ReadyForCommit };
        ReadyForCommitRun ready = new(new RunId(runGuid));

        Func<Task> missingDisplay = () => sut.FinalizeAndCompleteAsync(
            run,
            runId,
            runGuid,
            CreateRunRecord(runGuid),
            new ArchitectureRequest { RequestId = "req-1" },
            " ",
            "jwt:tenant:oid",
            ready,
            materialization,
            CancellationToken.None);

        Func<Task> missingId = () => sut.FinalizeAndCompleteAsync(
            run,
            runId,
            runGuid,
            CreateRunRecord(runGuid),
            new ArchitectureRequest { RequestId = "req-1" },
            "display",
            " ",
            ready,
            materialization,
            CancellationToken.None);

        await missingDisplay.Should().ThrowAsync<ArgumentException>();
        await missingId.Should().ThrowAsync<ArgumentException>();
    }

    private static ManifestDocument CreatePersistedManifest(Guid runGuid) =>
        new()
        {
            RunId = runGuid,
            ManifestId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ContextSnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            GraphSnapshotId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            FindingsSnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            DecisionTraceId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        };

    private static AuthorityCommitDecisionMaterializationResult CreateMaterialization(
        Guid runGuid,
        ManifestDocument manifestModel)
    {
        RuleAuditTrace trace = RuleAuditTrace.From(new RuleAuditTracePayload
        {
            RunId = runGuid,
            DecisionTraceId = manifestModel.DecisionTraceId,
        });
        DecisionTraceDto traceDto = DecisionTraceRecordMapper.ToDto(trace);

        return new AuthorityCommitDecisionMaterializationResult
        {
            ManifestModel = manifestModel,
            TraceDto = traceDto,
            Trace = trace,
            Contract = new Cm.GoldenManifest
            {
                RunId = runGuid.ToString("N"),
                SystemName = "AlphaSys",
                Metadata = new ManifestMetadata { ManifestVersion = "1.0.0" },
            },
            ContractWireJson = "{}",
            EvidencePackageForTelemetry = new AgentEvidencePackage(),
            AgentResultsForTelemetry = Array.Empty<AgentResult>(),
            FindingsForFinalization = new FindingsSnapshot(),
            ScopePolicyPackAssignments = Array.Empty<PolicyPackAssignment>(),
            SkipPersistingPipelineArtifacts = false,
        };
    }
}
