using ArchLucid.Application;
using ArchLucid.Application.Advisory;
using ArchLucid.Application.Agents;
using ArchLucid.Application.Alerts;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Authorization;
using ArchLucid.Application.Common;
using ArchLucid.Application.Billing;
using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Configuration;
using ArchLucid.Application.Connectors.Publishing;
using ArchLucid.Application.DataConsistency;
using ArchLucid.Application.CustomerSuccess;
using ArchLucid.Application.Determinism;
using ArchLucid.Application.Diagrams;
using ArchLucid.Application.Diffs;
using ArchLucid.Application.Evidence;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Exports.ArchitectureReviewBoard;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.PolicyPackDryRun.Stages;
using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.Governance.FindingReview;
using ArchLucid.Application.Integrations;
using ArchLucid.Application.Integrations.Confluence;
using ArchLucid.Application.Replay;
using ArchLucid.Application.Marketing;
using ArchLucid.Application.Notifications.Email;
using ArchLucid.Application.OperatorHome;
using ArchLucid.Application.Pilots;
using ArchLucid.Application.Planning;
using ArchLucid.Application.Reports;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Async;
using ArchLucid.Application.Runs.Async.Workers;
using ArchLucid.Application.Runs.Enrichment;
using ArchLucid.Application.Runs.ExecuteOwnership;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Findings.HeldCheck;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Application.Runs.Sample;
using ArchLucid.Application.Runs.TechnologyLedger;
using ArchLucid.Application.Search;
using ArchLucid.Application.Summaries;
using ArchLucid.Application.Support;
using ArchLucid.Application.Traceability;
using ArchLucid.Application.Explanation;
using ArchLucid.Application.Tenancy;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Connectors.Publishing;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Diagrams;
using ArchLucid.Core.Http;
using ArchLucid.Core.Persistence.ApplicationPorts.Agents;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Core.Hosting;
using ArchLucid.Core.Runs;
using ArchLucid.Host.Core.Demo;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Http;
using ArchLucid.Host.Core.Marketing;
using ArchLucid.Host.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Host.Composition.Startup.Modules;

partial class RunLifecycleOrchestrationCompositionRegistrar
{
    internal static void RegisterAuthorityOmissionBootProofFindingGovernancePorts(IServiceCollection services)
    {
        services.AddSingleton<IFindingTrustLabelMapper, FindingTrustLabelMapper>();
        services.AddSingleton<ICrossReviewFindingCorrelationService, CrossReviewFindingCorrelationService>();
        services.AddScoped<IFindingReviewTrailAppendService, FindingReviewTrailAppendService>();
        services.AddScoped<IFindingDispositionService, FindingDispositionService>();
        services.AddScoped<IRiskExceptionService, RiskExceptionService>();
        services.AddScoped<RiskExceptionConditionalApprovalRecordingService>();
        services.AddScoped<RiskExceptionConditionalApprovalRecordedPublisher>();
        services.AddScoped<ICrossReviewFindingLifecycleService, CrossReviewFindingLifecycleService>();
        services.AddScoped<IArchitectureRiskRegisterService, ArchitectureRiskRegisterService>();
        services.AddScoped<IArchitectureDecisionRegisterService, ArchitectureDecisionRegisterService>();
    }

    private static void RegisterFindingsQuery(IServiceCollection services)
    {
        services.AddScoped<IRunFindingsListStage, RunFindingsListStage>();
        services.AddScoped<IRunFindingsCsvExportStage, RunFindingsCsvExportStage>();
        services.AddScoped<IRunFindingsInspectStage, RunFindingsInspectStage>();
        services.AddScoped<Application.Runs.Query.IRunFindingsQueryService, Application.Runs.Query.RunFindingsQueryService>();
        services.AddScoped<Application.Runs.Query.Stages.IRunFindingsListStage, Application.Runs.Query.Stages.RunFindingsListStage>();
        services.AddScoped<Application.Runs.Query.Stages.IRunFindingsCsvExportStage, Application.Runs.Query.Stages.RunFindingsCsvExportStage>();
        services.AddScoped<Application.Runs.Query.Stages.IRunFindingsInspectStage, Application.Runs.Query.Stages.RunFindingsInspectStage>();
        services.AddSingleton<IFindingTrustLabelMapper, FindingTrustLabelMapper>();
        services.AddSingleton<ICrossReviewFindingCorrelationService, CrossReviewFindingCorrelationService>();
        // Scoped, not singleton: unlike pure correlation this reads the tenant's finding review trail (TB-2194).
        services.AddScoped<ICrossReviewFindingLifecycleService, CrossReviewFindingLifecycleService>();
        services.AddScoped<IRunDetailQueryService, RunDetailQueryService>();
        services.AddScoped<IFindingSemanticSupportBandLaneBComposeService, FindingSemanticSupportBandLaneBComposeService>();
        services.AddScoped<IFindingReviewTrailAppendService, FindingReviewTrailAppendService>();
        services.AddScoped<IFindingDispositionService, FindingDispositionService>();
        services.AddScoped<IRunOperatorGovernanceDispositionService, RunOperatorGovernanceDispositionService>();
        services.AddScoped<IRiskExceptionService, RiskExceptionService>();
        services.AddScoped<RiskExceptionConditionalApprovalRecordingService>();
        services.AddScoped<IConditionalRiskAcceptanceCurrentPolicyRevisionResolver,
            ConditionalRiskAcceptanceCurrentPolicyRevisionResolver>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationInventoryContext>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationPolicyPinState>();
        services.AddScoped<IConditionalRiskAcceptanceRevalidationChangeExpander, OperationalDependencyConditionalRiskAcceptanceChangeExpander>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationCoordinator>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationIndexSynchronizer>();
        services.AddScoped<IConditionalRiskAcceptanceRevalidationIndexMaintainer, ConditionalRiskAcceptanceRevalidationIndexMaintainer>();
        services.AddScoped<IRiskExceptionConditionalApprovalRecordedListener,
            ConditionalRiskAcceptanceRevalidationApprovalRecordedListener>();
        services.AddScoped<RiskExceptionConditionalApprovalRecordedPublisher>();
        services.AddScoped<IConditionalRiskAcceptanceObservedEvidenceProducer>(static sp =>
            new ConditionalRiskAcceptanceObservedEvidenceProducer(
                sp.GetService<IAuditControlEvaluationRepository>(),
                sp.GetRequiredService<IFindingInspectReadRepository>(),
                sp.GetService<IAuditAssessmentRepository>(),
                sp.GetService<IAuditEvidenceSnapshotRepository>(),
                sp.GetService<IAuditFrameworkRepository>()));
        services.AddScoped<IConditionalRiskAcceptanceApprovedConditionsProducer,
            ConditionalRiskAcceptanceApprovedConditionsProducer>();
        services.AddScoped<ConditionalRiskAcceptancePostSelectionLifecycleService>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator>();
        services.AddScoped<ConditionalRiskAcceptanceLifecycleReadService>();
        services.AddScoped<ConditionalRiskAcceptanceFindingDispositionSuppressionResolver>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationListener>();
        services.AddScoped<IConditionalRiskAcceptanceRevalidationListener>(static sp =>
            sp.GetRequiredService<ConditionalRiskAcceptanceRevalidationListener>());
        services.AddScoped<IConditionalRiskAcceptanceRevalidationFindingListener>(static sp =>
            sp.GetRequiredService<ConditionalRiskAcceptanceRevalidationListener>());
        services.AddScoped<IConditionalRiskAcceptanceRevalidationPolicyListener>(static sp =>
            sp.GetRequiredService<ConditionalRiskAcceptanceRevalidationListener>());
        services.AddScoped<IConditionalRiskAcceptanceRevalidationControlListener>(static sp =>
            sp.GetRequiredService<ConditionalRiskAcceptanceRevalidationListener>());
        services.AddScoped<ConditionalRiskAcceptanceAuditControlEvaluationRevalidationNotifier>();
        services.AddScoped<ConditionalRiskAcceptanceRevalidationTenantClockNotifier>();
        services.AddScoped<IConditionalRiskAcceptanceRevalidationClockListener>(static sp =>
            sp.GetRequiredService<ConditionalRiskAcceptanceRevalidationListener>());
        services.AddScoped<ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier>();
        services.AddScoped<IArchitectureRiskRegisterService, ArchitectureRiskRegisterService>();
        services.AddScoped<IArchitectureDecisionRegisterService, ArchitectureDecisionRegisterService>();
        services.AddScoped<IFindingAnalysisContextBuilder, FindingAnalysisContextBuilder>();
        services.AddScoped<IHeldCheckSecondPassService, HeldCheckSecondPassService>();
        services.AddScoped<IFindingVerificationScorer, FindingVerificationDeterministicScorer>();
        services.AddScoped<IFindingVerificationService, FindingVerificationService>();
        services.AddScoped<IFindingVerificationReportQueryService, FindingVerificationReportQueryService>();
        services.AddScoped<IFindingVerificationReportExportApplicationService, FindingVerificationReportExportApplicationService>();
    }
}
