using ArchLucid.Application.Analysis;
using ArchLucid.Application.Agents.Evidence;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

namespace ArchLucid.Application.Runs.Orchestration;

/// <inheritdoc cref="ICommitOutputIntegrityService" />
public sealed class CommitOutputIntegrityService(
    IScopeContextProvider scopeContextProvider,
    IAgentExecutionTraceRepository agentExecutionTraceRepository,
    IAgentOutputQualityGateOptionsResolver qualityGateOptionsResolver,
    IRunRepository runRepository,
    IRunStageOutcomesRepository runStageOutcomesRepository,
    IRunPolicyPackPinService runPolicyPackPinService,
    IRunEvidencePackagePinService runEvidencePackagePinService,
    IArchitectureKnowledgeModelAccess architectureKnowledgeModelAccess,
    IDraftRequestRepository draftRequestRepository,
    IArchitectureVersionRepository architectureVersionRepository,
    IFinalizeQualityGate finalizeQualityGate,
    IRunAssumptionAcknowledgementService runAssumptionAcknowledgementService,
    IFindingSemanticSupportBandFinalizeJudge semanticSupportBandFinalizeJudge,
    AgentInventoryFindingVerifier? agentInventoryFindingVerifier = null) : ICommitOutputIntegrityService
{
    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAgentExecutionTraceRepository _agentExecutionTraceRepository =
        agentExecutionTraceRepository ?? throw new ArgumentNullException(nameof(agentExecutionTraceRepository));

    private readonly IAgentOutputQualityGateOptionsResolver _qualityGateOptionsResolver =
        qualityGateOptionsResolver ?? throw new ArgumentNullException(nameof(qualityGateOptionsResolver));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IRunStageOutcomesRepository _runStageOutcomesRepository =
        runStageOutcomesRepository ?? throw new ArgumentNullException(nameof(runStageOutcomesRepository));

    private readonly IRunPolicyPackPinService _runPolicyPackPinService =
        runPolicyPackPinService ?? throw new ArgumentNullException(nameof(runPolicyPackPinService));

    private readonly IRunEvidencePackagePinService _runEvidencePackagePinService =
        runEvidencePackagePinService ?? throw new ArgumentNullException(nameof(runEvidencePackagePinService));

    private readonly IArchitectureKnowledgeModelAccess _architectureKnowledgeModelAccess =
        architectureKnowledgeModelAccess ?? throw new ArgumentNullException(nameof(architectureKnowledgeModelAccess));

    private readonly IDraftRequestRepository _draftRequestRepository =
        draftRequestRepository ?? throw new ArgumentNullException(nameof(draftRequestRepository));

    private readonly IArchitectureVersionRepository _architectureVersionRepository =
        architectureVersionRepository ?? throw new ArgumentNullException(nameof(architectureVersionRepository));

    private readonly IFinalizeQualityGate _finalizeQualityGate =
        finalizeQualityGate ?? throw new ArgumentNullException(nameof(finalizeQualityGate));

    private readonly IRunAssumptionAcknowledgementService _runAssumptionAcknowledgementService =
        runAssumptionAcknowledgementService ?? throw new ArgumentNullException(nameof(runAssumptionAcknowledgementService));

    private readonly IFindingSemanticSupportBandFinalizeJudge _semanticSupportBandFinalizeJudge =
        semanticSupportBandFinalizeJudge ?? throw new ArgumentNullException(nameof(semanticSupportBandFinalizeJudge));

    /// <inheritdoc />
    public async Task EnsurePassOrThrowAsync(
        ArchitectureRun run,
        string runId,
        FindingsSnapshot findings,
        ArchitectureRequest architectureRequest,
        IReadOnlyList<string>? acknowledgedAssumptionIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(architectureRequest);

        if (AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(findings))
            throw new ConflictException(AuthorityAnalysisCoverage.EvidenceConflictMessage);

        IReadOnlyList<string> structuralModeReasons =
            StructuralExecutionModeCommitGuard.GetBlockingReasons(run.StructuralExecutionMode);

        if (structuralModeReasons.Count > 0)
        {
            throw new ConflictException(
                "Commit blocked: structural execution mode is not decision-grade. "
                + string.Join(" ", structuralModeReasons));
        }

        if (Guid.TryParseExact(runId, "N", out Guid runGuid) || Guid.TryParse(runId, out runGuid))
        {
            IReadOnlyList<StageTimelineSummary> stageOutcomes =
                await _runStageOutcomesRepository.ListByRunIdAsync(runGuid, cancellationToken).ConfigureAwait(false);

            AuthorityRunLifecyclePhase phase = AuthorityRunLifecyclePhaseResolver.Resolve(
                run.GoldenManifestId,
                null,
                stageOutcomes);

            if (phase != AuthorityRunLifecyclePhase.Complete)
            {
                throw new ConflictException(
                    $"Commit blocked: authority lifecycle phase is {phase}; pipeline must be Complete before seal.");
            }
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        Persistence.Models.RunRecord? runHeader = null;

        if (Guid.TryParseExact(runId, "N", out Guid runGuidForHeader) || Guid.TryParse(runId, out runGuidForHeader))
        {
            runHeader =
                await _runRepository.GetByIdAsync(scope, runGuidForHeader, cancellationToken).ConfigureAwait(false);
        }

        (IReadOnlyList<string> architectureVersionPinReasons, Persistence.Models.RunRecord? architecturePinResolvedHeader) =
            await CommitArchitectureVersionPinIntegrityEvaluator.GetBlockingReasonsAsync(
                scope,
                runId,
                architectureRequest,
                _runRepository,
                _architectureVersionRepository,
                _architectureKnowledgeModelAccess,
                runHeader,
                cancellationToken)
            .ConfigureAwait(false);

        if (architectureVersionPinReasons.Count > 0)
            throw new ConflictException(architectureVersionPinReasons[0]);

        runHeader ??= architecturePinResolvedHeader;

        if (runHeader is not null)
        {
            IReadOnlyList<string> createTimePinReasons =
                await CommitCreateTimePinIntegrityEvaluator.GetBlockingReasonsAsync(
                    scope,
                    runId,
                    runHeader,
                    _runPolicyPackPinService,
                    _runEvidencePackagePinService,
                    _draftRequestRepository,
                    cancellationToken)
                .ConfigureAwait(false);

            if (createTimePinReasons.Count > 0)
                throw new ConflictException(createTimePinReasons[0]);
        }

        IReadOnlyList<string> provenanceViolations = DecisionGradeFindingProvenanceValidator.GetViolations(findings);

        if (provenanceViolations.Count > 0)
        {
            throw new ConflictException(
                "Commit blocked: one or more findings lack decision-grade provenance. "
                + string.Join(" ", provenanceViolations));
        }

        IReadOnlyList<string> agentInventoryReasons = await AgentInventoryCommitVerification.GetBlockingReasonsAsync(
            findings.Findings, runId, scope, agentInventoryFindingVerifier, cancellationToken).ConfigureAwait(false);
        if (agentInventoryReasons.Count > 0)
            throw new ConflictException("Commit blocked: " + string.Join(" ", agentInventoryReasons));

        HashSet<string> acknowledgedIds =
            await LoadAcknowledgedAssumptionIdsAsync(scope, runId, acknowledgedAssumptionIds, cancellationToken)
                .ConfigureAwait(false);

        IReadOnlyList<string> assumptionGateReasons =
            FinalizeAssumptionGateEvaluator.GetBlockingReasons(architectureRequest, findings, acknowledgedIds);

        if (assumptionGateReasons.Count > 0)
        {
            throw new ConflictException(
                "Commit blocked: existential assumptions require confirmation before finalize. "
                + string.Join(" ", assumptionGateReasons));
        }

        string canonicalRunId = AnalysisRunIdCanonicalization.CanonicalRunIdForLookup(runId);
        IReadOnlyList<AgentExecutionTrace> traces =
            await AnalysisRunIdCanonicalization.LoadExecutionTracesByRunIdAsync(
                _agentExecutionTraceRepository,
                scope,
                canonicalRunId,
                cancellationToken);

        AgentOutputQualityGateOptions gateOptions = _qualityGateOptionsResolver.Resolve(cancellationToken);
        IReadOnlyList<string> qualityReasons =
            RealCommitAgentOutputQualityGateEvaluator.GetBlockingReasons(run, gateOptions, traces);

        if (qualityReasons.Count > 0)
        {
            throw new ConflictException(
                "Commit blocked: agent output quality gate rejected one or more traces. "
                + string.Join(" ", qualityReasons));
        }

        // TB-2321: the UI scorecard already refuses these; the server must refuse them for direct API callers too.
        await _finalizeQualityGate
            .EnsurePassOrThrowAsync(scope, architectureRequest, findings, cancellationToken)
            .ConfigureAwait(false);

        if (runHeader is not null)
        {
            IReadOnlyList<string> evidenceIntegrityReasons =
                FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(runHeader, findings.Findings);

            if (evidenceIntegrityReasons.Count > 0)
            {
                throw new ConflictException(
                    "Commit blocked: finding evidence referential integrity failed. "
                    + string.Join(" ", evidenceIntegrityReasons));
            }
        }

        await _semanticSupportBandFinalizeJudge
            .ApplyAsync(run, findings, scope, cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<string> unsupportedSemanticSupportReasons =
            UnsupportedSemanticSupportFinalizeHoldEvaluator.GetBlockingReasons(run, gateOptions, findings.Findings);

        if (unsupportedSemanticSupportReasons.Count > 0)
        {
            throw new ConflictException(string.Join(" ", unsupportedSemanticSupportReasons));
        }
    }

    /// <summary>
    ///     Server-persisted acknowledgements (TB-2345 item 49) union the ids the caller sent in the commit body, so a
    ///     confirmation made in one browser session still counts when finalize is triggered elsewhere.
    /// </summary>
    private async Task<HashSet<string>> LoadAcknowledgedAssumptionIdsAsync(
        ScopeContext scope,
        string runId,
        IReadOnlyList<string>? requestAcknowledgedIds,
        CancellationToken cancellationToken)
    {
        HashSet<string> acknowledgedIds = RunAssumptionAcknowledgementJson.NormalizeIds(requestAcknowledgedIds);

        if (!Guid.TryParseExact(runId, "N", out Guid runGuid) && !Guid.TryParse(runId, out runGuid))
            return acknowledgedIds;

        IReadOnlySet<string> persistedIds = await _runAssumptionAcknowledgementService
            .GetAcknowledgedIdsAsync(scope, runGuid, cancellationToken)
            .ConfigureAwait(false);

        acknowledgedIds.UnionWith(persistedIds);

        return acknowledgedIds;
    }
}
