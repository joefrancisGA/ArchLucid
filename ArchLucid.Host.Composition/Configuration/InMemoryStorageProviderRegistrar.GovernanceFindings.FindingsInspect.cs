using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.Posture;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Core.AdminNotifications;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Feedback;
using ArchLucid.Core.Findings;
using ArchLucid.Core.GoToMarket;
using ArchLucid.Core.Persistence.ApplicationPorts.Agents;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Core.Persistence.ApplicationPorts.Findings;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Persistence.ApplicationPorts.Integrations;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Support;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Repositories;
using ArchLucid.Host.Composition.GoToMarket;
using ArchLucid.Persistence.AdminNotifications;
using ArchLucid.Persistence.Agents;
using ArchLucid.Persistence.Architecture;
using ArchLucid.Persistence.AzureExtractor;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Feedback;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.Governance.Posture;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Roi;
using ArchLucid.Persistence.Support;
using ArchLucid.Persistence.WeeklyDigest;

namespace ArchLucid.Host.Composition.Configuration;

internal sealed partial class InMemoryStorageProviderRegistrar
{
    private static void RegisterGovernanceFindingsFindingsInspect(IServiceCollection services)
    {
        services.AddSingleton<IFindingsSnapshotRepository>(static sp =>
            new InMemoryFindingsSnapshotRepository(sp.GetRequiredService<IScopeContextProvider>()));
        services.AddSingleton<IFindingRecordMuteRepository, InMemoryFindingRecordMuteRepository>();
        services.AddSingleton<IFindingSemanticSupportBandOverlayRepository, InMemoryFindingSemanticSupportBandOverlayRepository>();
        services.AddSingleton<FindingSemanticSupportBandOverlayWriter>();
        services.AddSingleton<IFindingRecordRemediationAssignmentRepository, InMemoryFindingRecordRemediationAssignmentRepository>();
        services.AddSingleton<IFindingInspectReadRepository>(sp =>
            new InMemoryFindingInspectReadRepository(sp.GetRequiredService<IAuthorityQueryService>()));
        services.AddSingleton<IDecisionTraceRepository, InMemoryDecisionTraceRepository>();
        services.AddSingleton<IAdminNotificationsRepository, NoOpAdminNotificationsRepository>();
        services.AddSingleton<ICoverageEngineeringRepository, NoOpCoverageEngineeringRepository>();
        services.AddSingleton<IRoiBulletinAggregateReader, InMemoryRoiBulletinAggregateReader>();
        services.AddSingleton<IReferenceEvidenceRunLookup, InMemoryReferenceEvidenceRunLookup>();
        services.AddSingleton<ITenantNotificationChannelPreferencesRepository, InMemoryTenantNotificationChannelPreferencesRepository>();
        services.AddSingleton<IOperatorSavedViewRepository, InMemoryOperatorSavedViewRepository>();
        services.AddSingleton<ISupportProblemReportRepository, InMemorySupportProblemReportRepository>();
        services.AddSingleton<IDraftRequestRepository, InMemoryDraftRequestRepository>();
        services.AddSingleton<IWeeklyArchitectureCriticalFindingSummaryRepository,
            InMemoryWeeklyArchitectureCriticalFindingSummaryRepository>();
        services.AddSingleton<IFindingFeedbackRepository, InMemoryFindingFeedbackRepository>();
        services.AddSingleton<IFindingInsightSignalRepository>(static sp =>
            new InMemoryFindingInsightSignalRepository(sp.GetRequiredService<IAuthorityQueryService>()));
        services.AddSingleton<IAppendOnlyFindingVerificationReportRepository, InMemoryFindingVerificationReportRepository>();
        services.AddSingleton<IFindingReviewTrailRepository, NoOpFindingReviewTrailRepository>();
        // Demo host only — NoOpFindingDispositionConcurrencyRepository is not ADR 0076 CAS.
        services.AddSingleton<IFindingDispositionConcurrencyRepository, NoOpFindingDispositionConcurrencyRepository>();
        services.AddSingleton<IRiskExceptionRepository, NoOpRiskExceptionRepository>();
        services.AddSingleton<IRiskExceptionConditionalApprovalReader, NoOpConditionalApprovalHistoryReader>();
        services.AddSingleton<IRiskExceptionConditionalApprovalWriter, UnavailableRiskExceptionConditionalApprovalWriter>();
        services.AddSingleton<IConditionalRiskAcceptanceRevalidationIndexStore, InMemoryConditionalRiskAcceptanceRevalidationIndexStore>();
        services.AddSingleton<IConditionalRiskAcceptanceLifecycleStore, InMemoryConditionalRiskAcceptanceLifecycleStore>();
        services.AddSingleton<IArchitectureRiskRegisterQuery, NoOpArchitectureRiskRegisterQuery>();
        services.AddSingleton<IArchitecturePostureReader, NoOpArchitecturePostureReader>();
        services.AddSingleton<IAgentToolInvocationRecordRepository, InMemoryAgentToolInvocationRecordRepository>();
        services.AddSingleton<IArchitectureDecisionRegisterQuery, NoOpArchitectureDecisionRegisterQuery>();
        services.AddSingleton<IImportedArchitectureRequestRepository, NoOpImportedArchitectureRequestRepository>();
        services.AddSingleton<IAzureExtractorPackageRepository, NoOpAzureExtractorPackageRepository>();
        services.AddSingleton<ICloudInventoryExtractorPackageRepository, NoOpCloudInventoryExtractorPackageRepository>();
        services.AddSingleton<IAzureInventorySnapshotRepository, NoOpAzureInventorySnapshotRepository>();
        services.AddSingleton<IAzureInventoryDiffRepository, NoOpAzureInventoryDiffRepository>();
        services.AddSingleton<IAzureInventoryBaselineRepository, NoOpAzureInventoryBaselineRepository>();
        services.AddSingleton<IAzureInventoryDriftApprovalRepository, NoOpAzureInventoryDriftApprovalRepository>();
        services.AddSingleton<IAzureInventoryDiffNarrativeRepository, NoOpAzureInventoryDiffNarrativeRepository>();
        services.AddSingleton<IAdvisoryTerraformRepresentationRepository, NoOpAdvisoryTerraformRepresentationRepository>();
        services.AddSingleton<InMemoryCloudResourceIdentityDirectory>();
        services.AddSingleton<ICloudResourceIdentityDirectory>(static sp =>
            sp.GetRequiredService<InMemoryCloudResourceIdentityDirectory>());
        services.AddSingleton<IAuditFrameworkRepository, NoOpAuditFrameworkRepository>();
        services.AddSingleton<IAuditEvidenceRequirementRepository, NoOpAuditEvidenceRequirementRepository>();
        services.AddSingleton<IAuditControlEvaluationRepository, NoOpAuditControlEvaluationRepository>();
        services.AddSingleton<IAuditAssessmentRepository, NoOpAuditAssessmentRepository>();
        services.AddSingleton<IProjectScopedAuditAssessmentRepository>(static sp =>
            new ProjectScopedAuditAssessmentRepositoryAdapter(sp.GetRequiredService<IAuditAssessmentRepository>()));
        services.AddSingleton<IAuditEvidenceSnapshotRepository, NoOpAuditEvidenceSnapshotRepository>();
        services.AddSingleton<IProjectScopedAuditEvidenceSnapshotRepository>(static sp =>
            new ProjectScopedAuditEvidenceSnapshotRepositoryAdapter(sp.GetRequiredService<IAuditEvidenceSnapshotRepository>()));
        services.AddSingleton<IAuditManualEvidenceRepository, NoOpAuditManualEvidenceRepository>();
        services.AddSingleton<IAuditControlTimelineRepository, NoOpAuditControlTimelineRepository>();
        services.AddSingleton<ISecurityCrosswalkRepository, NoOpSecurityCrosswalkRepository>();
        services.AddSingleton<IOperationalSecurityFindingRepository, NoOpOperationalSecurityFindingRepository>();
        services.AddSingleton<IProjectScopedOperationalSecurityFindingRepository>(static sp =>
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(sp.GetRequiredService<IOperationalSecurityFindingRepository>()));
        services.AddSingleton<ISecurityEvidencePathRepository, NoOpSecurityEvidencePathRepository>();
        services.AddSingleton<ISecurityEvidencePathSearchCoverageRepository, NoOpSecurityEvidencePathSearchCoverageRepository>();
        services.AddSingleton<ISecurityEvidencePathExplanationRepository, NoOpSecurityEvidencePathExplanationRepository>();
        services.AddSingleton<ISecurityEvidencePathRankRepository, NoOpSecurityEvidencePathRankRepository>();
        services.AddSingleton<ISecurityEvidenceCutPointRepository, NoOpSecurityEvidenceCutPointRepository>();
        services.AddSingleton<ISecurityEvidencePathRoutingRepository, NoOpSecurityEvidencePathRoutingRepository>();
        services.AddSingleton<IOperationalSecurityExceptionRepository, NoOpOperationalSecurityExceptionRepository>();
        services.AddSingleton<ISecurityAssetAssertionRepository, NoOpSecurityAssetAssertionRepository>();
        services.AddSingleton<ISecurityDeclaredConnectionRepository, NoOpSecurityDeclaredConnectionRepository>();
        services.AddSingleton<IOperatorInferredConnectionRepository, NoOpOperatorInferredConnectionRepository>();
        services.AddSingleton<ISecureNowQuestionDispositionRepository, NoOpSecureNowQuestionDispositionRepository>();
        services.AddSingleton<IRemediationPatternRepository, NoOpRemediationPatternRepository>();
        services.AddSingleton<IRemediationPatternMatchRepository, NoOpRemediationPatternMatchRepository>();
        services.AddSingleton<IRemediationInstanceRepository, NoOpRemediationInstanceRepository>();
        services.AddSingleton<IProjectScopedRemediationInstanceRepository>(static sp =>
            new ProjectScopedRemediationInstanceRepositoryAdapter(sp.GetRequiredService<IRemediationInstanceRepository>()));
        services.AddSingleton<IVerifiedRemediationControlAssociationRepository, InMemoryVerifiedRemediationControlAssociationRepository>();
        services.AddSingleton<IRemediationPrioritizationRepository, NoOpRemediationPrioritizationRepository>();
        services.AddSingleton<IRemediationWaveRepository, NoOpRemediationWaveRepository>();
        services.AddSingleton<IArchitectureDiagramModelRepository, NoOpArchitectureDiagramModelRepository>();
        services.AddSingleton<IArchitectureDiagramReconciliationRepository, NoOpArchitectureDiagramReconciliationRepository>();
        services.AddSingleton<IInfrastructureDiagramComparisonRepository, NoOpInfrastructureDiagramComparisonRepository>();
        services.AddSingleton<IInfrastructureDiagramNodeMappingRepository, NoOpInfrastructureDiagramNodeMappingRepository>();
        services.AddSingleton<IInfrastructureDiagramDocumentationDecisionRepository, InMemoryInfrastructureDiagramDocumentationDecisionRepository>();
        services.AddSingleton<InMemoryTenantBrandingProfileRepository>();
        services.AddSingleton<ITenantBrandingProfileRepository>(static sp =>
            new TenantBrandingProfileRepositoryWithCacheInvalidation(
                sp.GetRequiredService<InMemoryTenantBrandingProfileRepository>(),
                sp.GetRequiredService<ITenantBrandingCacheInvalidator>()));
        services.AddSingleton<IBrandAssetRepository, InMemoryBrandAssetRepository>();
    }
}
