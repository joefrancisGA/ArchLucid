using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Configuration;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Services.Findings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ArchLucid.Decisioning.Services;

/// <summary>Composes <see cref="FindingsOrchestrator" /> stage handlers for tests and manual wiring.</summary>
internal static class FindingsOrchestratorComposer
{
    internal static FindingsOrchestrator Compose(
        IEnumerable<IFindingEngine> engines,
        IFindingPayloadValidator validator,
        IOptions<HumanReviewFindingOptions> humanReviewOptions,
        IOptions<InsightDensityGateOptions> insightDensityGateOptions,
        TimeProvider? timeProvider = null,
        IEnumerable<IEffectfulFindingEngine>? effectfulEngines = null,
        IScopeContextProvider? scopeContextProvider = null,
        IEffectiveGovernanceLoader? effectiveGovernanceLoader = null,
        IPortfolioRecurrenceCurrentReviewIdentitySource? portfolioRecurrenceCurrentReviewIdentitySource = null,
        IProseAssumptionFindingGenerator? proseAssumptionFindingGenerator = null,
        IInsightDensityGate? scoringGateOverride = null)
    {
        ArgumentNullException.ThrowIfNull(engines);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(humanReviewOptions);
        ArgumentNullException.ThrowIfNull(insightDensityGateOptions);

        IFindingsPolicyStampStage policyStampStage = new FindingsPolicyStampStage(
            scopeContextProvider,
            effectiveGovernanceLoader,
            NullLogger<FindingsPolicyStampStage>.Instance);

        IFindingsEngineInvokeStage engineInvokeStage = new FindingsEngineInvokeStage(
            engines,
            validator,
            NullLogger<FindingsEngineInvokeStage>.Instance,
            timeProvider,
            effectfulEngines,
            portfolioRecurrenceCurrentReviewIdentitySource);

        IFindingsInsightGeneratorStage insightGeneratorStage = new FindingsInsightGeneratorStage(
            NoOpInsightFindingGenerator.Instance,
            NullLogger<FindingsInsightGeneratorStage>.Instance);

        // Tests and manual wiring stay deterministic: prose extraction is a Real-mode Premium path, so the
        // composed pipeline defaults to the no-op generator and the stage contributes nothing (DX-55).
        IFindingsProseAssumptionStage proseAssumptionStage = new FindingsProseAssumptionStage(
            proseAssumptionFindingGenerator ?? NoOpProseAssumptionFindingGenerator.Instance,
            NullLogger<FindingsProseAssumptionStage>.Instance);

        IFindingsMergeAndGateStage mergeAndGateStage = new FindingsMergeAndGateStage(
            humanReviewOptions,
            insightDensityGateOptions,
            new FindingProvenanceValidator(),
            Microsoft.Extensions.Options.Options.Create(new FindingSemanticSupportBandOptions()),
            NoOpFindingSemanticSupportBandLlmJudge.Instance,
            timeProvider)
        {
            ScoringGateOverride = scoringGateOverride,
        };

        IFindingsChecklistClusterStage checklistClusterStage = new FindingsChecklistClusterStage();
        IFindingsDecisionGradeFusionStage decisionGradeFusionStage = new FindingsDecisionGradeFusionStage();

        IFindingsSnapshotEmitStage snapshotEmitStage = new FindingsSnapshotEmitStage(
            NullLogger<FindingsSnapshotEmitStage>.Instance);

        return new FindingsOrchestrator(
            policyStampStage,
            engineInvokeStage,
            insightGeneratorStage,
            proseAssumptionStage,
            mergeAndGateStage,
            checklistClusterStage,
            decisionGradeFusionStage,
            snapshotEmitStage);
    }

    internal static FindingsOrchestrator Compose(
        IEnumerable<IFindingEngine> engines,
        IFindingPayloadValidator validator,
        IOptions<HumanReviewFindingOptions> humanReviewOptions,
        IInsightDensityGate insightDensityGate,
        TimeProvider? timeProvider = null,
        IEnumerable<IEffectfulFindingEngine>? effectfulEngines = null,
        IScopeContextProvider? scopeContextProvider = null,
        IEffectiveGovernanceLoader? effectiveGovernanceLoader = null,
        IPortfolioRecurrenceCurrentReviewIdentitySource? portfolioRecurrenceCurrentReviewIdentitySource = null,
        IProseAssumptionFindingGenerator? proseAssumptionFindingGenerator = null)
    {
        ArgumentNullException.ThrowIfNull(insightDensityGate);

        return Compose(
            engines,
            validator,
            humanReviewOptions,
            Options.Create(new InsightDensityGateOptions()),
            timeProvider,
            effectfulEngines,
            scopeContextProvider,
            effectiveGovernanceLoader,
            portfolioRecurrenceCurrentReviewIdentitySource,
            proseAssumptionFindingGenerator,
            scoringGateOverride: insightDensityGate);
    }
}
