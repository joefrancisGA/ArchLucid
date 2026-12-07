using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Common;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.UserPreferences;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Repositories;
using ArchLucid.Decisioning.Validation;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>Minimal FinalizeReadinessService wiring for FND-116 integrity-gate regressions.</summary>
internal static class FinalizeReadinessServiceFnd116Harness
{
    internal static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    internal static FinalizeReadinessService Create(
        IRunRepository runRepository,
        IPreFinalizeChecklistService checklistService,
        FindingsSnapshot findingsSnapshot,
        TransparencyTrail transparencyTrail)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(provider => provider.GetCurrentScope()).Returns(TestScope);

        Mock<IAgentTaskRepository> tasks = new();
        tasks.Setup(repository => repository.GetByRunIdAsync(TestScope, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IArchitectureRequestRepository> requests = new();
        requests.Setup(repository => repository.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string id, CancellationToken _) => new ArchitectureRequest
            {
                RequestId = id,
                IntakeTransparencyTrail = transparencyTrail,
            });

        Mock<IFindingsSnapshotRepository> snapshots = new();
        snapshots.Setup(repository => repository.GetByIdAsync(TestScope, findingsSnapshot.FindingsSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(findingsSnapshot);

        Mock<IFindingReviewTrailRepository> reviewTrail = new();
        reviewTrail.Setup(repository => repository.ListForFindingIdsSinceUtcAsync(
                It.IsAny<Guid>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IAgentExecutionTraceRepository> traces = new();
        traces.Setup(repository => repository.GetByRunIdAsync(TestScope, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IRunStageOutcomesRepository> stageOutcomes = new();
        stageOutcomes.Setup(repository => repository.ListByRunIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IAgentOutputQualityGateOptionsResolver> qualityOptions = new();
        qualityOptions.Setup(resolver => resolver.Resolve(It.IsAny<CancellationToken>()))
            .Returns(new AgentOutputQualityGateOptions());

        Mock<IRunAssumptionAcknowledgementService> assumptionAcks = new();
        assumptionAcks.Setup(service => service.GetAcknowledgedIdsAsync(TestScope, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));

        Mock<IUserWorkspaceModeReader> workspaceMode = new();
        workspaceMode.Setup(reader => reader.IsWorkingDeskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IActorContext> actor = new();
        actor.Setup(context => context.GetActor()).Returns("operator@test");
        actor.Setup(context => context.GetActorId()).Returns("operator@test");

        Mock<IPreCommitGovernanceGate> gate = new();
        gate.Setup(g => g.EvaluateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PreCommitGateResult.Allowed());

        Mock<IRunPolicyPackPinService> policyPackPins = new();
        policyPackPins.Setup(service => service.VerifyPinIntegrityOrThrowAsync(It.IsAny<RunRecord>(), It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IRunEvidencePackagePinService> evidencePackagePins = new();
        evidencePackagePins.Setup(service => service.VerifyPinIntegrityOrThrowAsync(It.IsAny<RunRecord>(), It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IArchitectureKnowledgeModelAccess> knowledgeModelAccess = new();
        knowledgeModelAccess.Setup(access => access.GetForRunAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ArchitectureKnowledgeModel?>(null));

        Mock<IDraftRequestRepository> drafts = new();
        drafts.Setup(repository => repository.GetBySpawnedRunIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DraftRequestResponse?)null);

        Mock<IArchitectureVersionRepository> architectureVersions = new();
        architectureVersions.Setup(repository => repository.GetByIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ArchitectureVersionRecord?)null);

        Mock<IPreCommitGovernanceBlockExplainer> blockExplainer = new();
        blockExplainer.Setup(explainer => explainer.ExplainAsync(It.IsAny<PreCommitGateResult>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        Mock<ITechnologyLedgerRepository> technologyLedger = new();
        technologyLedger.Setup(repository => repository.GetByRunIdAsync(It.IsAny<ScopeContext>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return new FinalizeReadinessService(
            scopeProvider.Object,
            runRepository,
            tasks.Object,
            requests.Object,
            snapshots.Object,
            reviewTrail.Object,
            traces.Object,
            stageOutcomes.Object,
            qualityOptions.Object,
            assumptionAcks.Object,
            workspaceMode.Object,
            actor.Object,
            checklistService,
            technologyLedger.Object,
            new TechnologyConsistencyFindingEngine(),
            Options.Create(new TechnologyConsistencyFindingEngineOptions { Enabled = false }),
            new FindingEvidenceLinkageFindingEngine(),
            Options.Create(new FindingEvidenceLinkageFindingEngineOptions { Enabled = false }),
            gate.Object,
            policyPackPins.Object,
            evidencePackagePins.Object,
            knowledgeModelAccess.Object,
            drafts.Object,
            architectureVersions.Object,
            blockExplainer.Object,
            Options.Create(new PreCommitGovernanceGateOptions { PreCommitGateEnabled = true }),
            Options.Create(new FinalizeQualityGateOptions { Enabled = true }),
            Options.Create(new ExplainGovernanceBlocksOptions { Enabled = false }),
            Mock.Of<IFindingSemanticSupportBandFinalizeJudge>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<FinalizeReadinessService>>());
    }
}