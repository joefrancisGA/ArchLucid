using ArchLucid.AgentRuntime;
using ArchLucid.AgentRuntime.Explanation;
using ArchLucid.AgentRuntime.Explanation.Stages;
using ArchLucid.Application;
using ArchLucid.Application.Authorization;
using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Common;
using ArchLucid.Application.Diffs;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Governance;
using ArchLucid.Application.OperatorHome;
using ArchLucid.Application.Pilots;
using ArchLucid.Application.Agents;
using ArchLucid.Application.Configuration;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Support;
using ArchLucid.Contracts.Abstractions.ProductLearning;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Explanation;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Runs;
using ArchLucid.Application.Roi;
using ArchLucid.Application.Tenancy;
using ArchLucid.Application.Runs.TechnologyLedger;
using ArchLucid.Application.Architecture;
using ArchLucid.Core.Agents;
using ArchLucid.Core.Explanation;
using ArchLucid.Retrieval.Embedding;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Llm;
using ArchLucid.Host.Composition.Startup.Modules;
using ArchLucid.Host.Composition.Startup.Modules.Agents;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Http;
using ArchLucid.Host.Core.Llm;
using ArchLucid.Persistence.Coordination.Retrieval;
using ArchLucid.Retrieval.ProductLearning;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Host.Composition.Composition;

/// <summary>
///     Shared DI adapters required when the three OP-05 facades compose without authority (FND-196 boot proof only).
/// </summary>
internal static class AuthorityOmissionBootProofAdapterRegistrar
{
    internal static void RegisterWhenActive(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (!CompositionAuthorityOmissionMode.IsActive(configuration))
            return;

        RegisterCompositionModules();
        RegisterBootProofPortsAndServices_Part1();

        void RegisterCompositionModules()
        {
            ContextIngestionCompositionRegistrar.Register(services, configuration);
            CoordinatorArtifactsCompositionModule.RegisterAuthorityOmissionBootProofCoordinator(services, configuration);
            PipelineCompositionModule.RegisterAuthorityOmissionBootProofPipelinePorts(services, configuration);
            RunLifecycleOrchestrationCompositionRegistrar.RegisterAuthorityOmissionBootProofPorts(services, configuration);
            AgentExecutionCompositionModule.RegisterAuthorityOmissionBootProofQuickScan(services, configuration);
            AgentLlmSupportCompositionModule.Register(services, configuration);
        }

        void RegisterBootProofPortsAndServices_Part1()
        {
            services.TryAddSingleton<IRetrievalIndexingOutboxProcessor, AuthorityOmissionBootProofRetrievalIndexingOutboxProcessor>();

            services.TryAddScoped<IActorContext, HttpActorContext>();
            services.TryAddScoped<ICallerRoleAccessor, HttpCallerRoleAccessor>();
            services.TryAddScoped<IBaselineMutationAuditService, BaselineMutationAuditService>();
            services.TryAddScoped<IProductLearningPlanningRetrievalContributor, NullProductLearningPlanningRetrievalContributor>();
            services.TryAddScoped<IRunDetailQueryService, AuthorityOmissionBootProofRunDetailQueryService>();
            services.TryAddScoped<ILlmMonthlyTenantDollarBudgetStatusService, LlmMonthlyTenantDollarBudgetStatusService>();
            services.TryAddScoped<IFeaturedCompletedSampleService, FeaturedCompletedSampleService>();
            services.TryAddSingleton<ILlmCostEstimator, LlmCostEstimator>();
            services.TryAddScoped<ArchLucid.Core.Llm.IAgentCompletionClient, JsonCompletionClientAdapter>();
            services.TryAddSingleton<ISupportBundleAssembler, SupportBundleAssembler>();
            services.TryAddScoped<IAgentResultDiffService, AgentResultDiffService>();
        }
        services.TryAddScoped<IRunSummaryOnePagerExportService, RunSummaryOnePagerExportService>();
        services.TryAddScoped<IGovernanceDigestDecisionNeededComposer, GovernanceDigestDecisionNeededComposer>();
        services.TryAddScoped<IPilotRunDeltaComputer, PilotRunDeltaComputer>();
        services.TryAddScoped<IPolicyPackGovernanceDryRunService, PolicyPackGovernanceDryRunService>();
        services.TryAddScoped<IAuthorityRunOrchestrator, AuthorityOmissionBootProofAuthorityRunOrchestrator>();
        services.TryAddScoped<IArchitectureRunCreateOrchestrator, AuthorityOmissionBootProofArchitectureRunCreateOrchestrator>();
        services.TryAddScoped<IArchitectureRunExecuteOrchestrator, AuthorityOmissionBootProofArchitectureRunExecuteOrchestrator>();
        services.TryAddScoped<TechnologyLedgerRequestSeeder>();
        services.TryAddSingleton<ILlmCostEstimationUsdRateOverride>(NoOpLlmCostEstimationUsdRateOverride.Instance);
        services.TryAddScoped<IFindingEvidenceChainService, FindingEvidenceChainService>();
        services.TryAddScoped<ITenantEstimatedUsdSavingsResolver, TenantEstimatedUsdSavingsResolver>();
        services.TryAddScoped<ISponsorRoiSummaryService, SponsorRoiSummaryService>();
        services.TryAddScoped<SponsorRoiSummaryBuilder>();
        services.TryAddScoped<TechnologyLedgerEvidenceSeeder>();
        services.TryAddScoped<IArchitectureAnalysisDocxExportService, DocxArchitectureAnalysisExportService>();
        services.TryAddScoped<IAgentOutputQualityGateOptionsResolver, AgentOutputQualityGateOptionsResolver>();
        services.TryAddScoped<ITechnologyConsistencyFindingEngine, TechnologyConsistencyFindingEngine>();
        services.TryAddScoped<IReRunExecuteSealedManifestPinGate, ReRunExecuteSealedManifestPinGate>();
        services.TryAddScoped<IRunExplanationSummaryService, RunExplanationSummaryService>();
        services.TryAddSingleton<IEmbeddingService, FakeEmbeddingService>();
        AgentModelTierCompositionModule.RegisterAuthorityOmissionBootProofCatalog(services, configuration);
        services.TryAddScoped<IRiskExceptionConditionalApprovalRecordedListener, AuthorityOmissionBootProofRiskExceptionConditionalApprovalRecordedListener>();
        services.TryAddScoped<IArchitectureAnalysisConsultingDocxExportService, ConsultingDocxArchitectureAnalysisExportService>();
        services.TryAddScoped<IExplanationService, ExplanationService>();
        services.TryAddScoped<IFindingEvidenceLinkageFindingEngine, FindingEvidenceLinkageFindingEngine>();
        services.TryAddScoped<SponsorRoiRunCollector>();
        services.TryAddScoped<IAgentConfidenceCalibrationService, AgentConfidenceCalibrationService>();
        services.TryAddSingleton<IRunStateTransitionService, Application.Runs.RunStateTransitionService>();
        RetrievalCompositionModule.RegisterAuthorityOmissionBootProofChunking(services);
        services.TryAddScoped<IExplanationSignalStage, ExplanationSignalStage>();
        services.TryAddScoped<IAgentConfidenceCalibrator, AgentConfidenceCalibrator>();
        services.TryAddScoped<IModelExecutionProfileResolver, ModelExecutionProfileResolver>();
        services.TryAddScoped<IConsultingDocxTemplateOptionsProvider, DefaultConsultingDocxTemplateOptionsProvider>();
        services.TryAddScoped<IFindingMergeConflictResolutionService, FindingMergeConflictResolutionService>();
        services.TryAddSingleton<IPolicyPackRuleTemplatesService, PolicyPackRuleTemplatesService>();
        services.TryAddScoped<SponsorRoiPricingLabelResolver>();
        services.TryAddSingleton<IDeterministicExplanationService, DeterministicExplanationService>();
        services.TryAddScoped<IDocumentLogoProvider, FileSystemDocumentLogoProvider>();
        services.TryAddScoped<IPolicyPackContentAuthoringValidationService, PolicyPackContentAuthoringValidationService>();
        services.TryAddScoped<SponsorRoiTenantPricingContextResolver>();
        services.TryAddScoped<IWorkspaceModelExecutionProfileService, WorkspaceModelExecutionProfileService>();
        services.TryAddScoped<IExplanationLlmNarrativeStage, ExplanationLlmNarrativeStage>();
        services.TryAddScoped<IReviewModelAliasResolver, ReviewModelAliasResolver>();
        services.TryAddScoped<IRunExportAuditService, RunExportAuditService>();
        services.TryAddScoped<RoiCostEvidenceFreshnessEvaluator>();
        services.TryAddScoped<IExplanationFallbackStage, ExplanationFallbackStage>();
        services.TryAddScoped<IFindingVerificationScorer, FindingVerificationDeterministicScorer>();
        services.TryAddScoped<IFindingVerificationService, FindingVerificationService>();
        services.TryAddScoped<RoiCostEvidenceCollectionResolver>();
        services.TryAddScoped<IWorkspaceAllowedEngineSetService, WorkspaceAllowedEngineSetService>();
        services.TryAddScoped<IExternalSubprocessorEngineAcknowledgmentService, ExternalSubprocessorEngineAcknowledgmentService>();
        services.TryAddScoped<IRunEvidencePackagePinService, RunEvidencePackagePinService>();
        services.TryAddScoped<SponsorRoiHistoryBuilder>();
        services.TryAddScoped<IRunCreatePinOrchestrator, RunCreatePinOrchestrator>();
        services.TryAddScoped<SponsorRoiExportBuilder>();
        services.TryAddScoped<IRunPolicyPackPinService, RunPolicyPackPinService>();
        services.TryAddScoped<CrossTenantPortfolioSummaryBuilder>();
        services.TryAddScoped<IRunGovernanceScopePinService, RunGovernanceScopePinService>();
        services.TryAddScoped<IRealizedValueAttestationService, RealizedValueAttestationService>();
    }
}