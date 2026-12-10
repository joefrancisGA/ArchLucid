using ArchLucid.Application.Analysis;
using ArchLucid.Application.Graphviz;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.Ask;
using ArchLucid.Application.InfraEvidence.Branding;
using ArchLucid.ArtifactSynthesis.Branding;
using ArchLucid.ArtifactSynthesis.Mermaid;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Application.InfraEvidence.AuditEvidence;
using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.OperationalSecurityExceptions;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Application.InfraEvidence.OperatorInferredConnections;
using ArchLucid.Application.InfraEvidence.SecureNowQuestionDispositions;
using ArchLucid.Application.InfraEvidence.SecurityDeclaredConnections;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationMetrics;
using ArchLucid.Application.InfraEvidence.RemediationPatterns;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.InfraEvidence.RemediationPrioritization;
using ArchLucid.Application.InfraEvidence.RemediationWaves;
using ArchLucid.Application.InfraEvidence.SecurityCrosswalk;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Diagrams;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Startup.Modules;

/// <summary>Infrastructure-evidence plane application and persistence registrations.</summary>
public static class InfraEvidenceCompositionModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GraphvizOptions>(configuration.GetSection(GraphvizOptions.SectionName));
        services.AddScoped<IGraphvizLayoutRenderer, GraphvizFdpLayoutRenderer>();
        services.AddScoped<IAzureInventorySnapshotHeaderService, AzureInventorySnapshotHeaderService>();
        services.AddScoped<OperationalSafetyPolicySettings>();
        services.AddScoped<IAzureInventorySnapshotMaterializer, AzureInventorySnapshotMaterializer>();
        services.AddScoped<IAzureInventoryDiffService, AzureInventoryDiffService>();
        services.AddScoped<IInventoryChangeJournal, InventoryChangeJournal>();
        services.Configure<InventoryChangeDeliveryCheckpointOptions>(
            configuration.GetSection(InventoryChangeDeliveryCheckpointOptions.SectionName));
        services.AddScoped<UnconfiguredInventoryChangeDeliveryCheckpoint>();
        services.AddScoped<IInventoryChangeDeliveryCheckpoint>(static provider =>
        {
            InventoryChangeDeliveryCheckpointOptions options =
                provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<InventoryChangeDeliveryCheckpointOptions>>().Value;

            if (!options.Enabled)
                return provider.GetRequiredService<UnconfiguredInventoryChangeDeliveryCheckpoint>();

            SqlScopedInventoryChangeDeliveryCheckpoint? sql =
                provider.GetService<SqlScopedInventoryChangeDeliveryCheckpoint>();

            if (sql is null)
            {
                throw new InvalidOperationException(
                    $"{InventoryChangeDeliveryCheckpointOptions.SectionName}:Enabled is set to true, but no " +
                    $"{nameof(SqlScopedInventoryChangeDeliveryCheckpoint)} is registered. " +
                    $"Register {nameof(SqlScopedInventoryChangeDeliveryCheckpoint)} (and its required SQL dependencies) " +
                    $"or set {InventoryChangeDeliveryCheckpointOptions.SectionName}:Enabled to false.");
            }

            return sql;
        });
        services.AddScoped<IAdvisoryTerraformRepresentationService, AdvisoryTerraformRepresentationService>();
        services.AddScoped<IAzureInventoryBaselineService, AzureInventoryBaselineService>();
        services.AddScoped<IAzureInventoryDriftClassificationService, AzureInventoryDriftClassificationService>();
        services.AddScoped<IAzureInventoryDriftApprovalService, AzureInventoryDriftApprovalService>();
        services.AddScoped<IAzureInventoryDiffNarrativeService, AzureInventoryDiffNarrativeService>();
        services.AddScoped<IInfraEvidenceDriftWorkbenchQueryService, InfraEvidenceDriftWorkbenchQueryService>();
        services.AddScoped<IAzureInventorySnapshotDeleteService, AzureInventorySnapshotDeleteService>();
        services.AddSingleton<SecureNowProjectionReuseObserver>();
        services.AddScoped<IAzureInventorySnapshotGraphResolver, AzureInventorySnapshotGraphResolver>();
        services.AddScoped<OperationalDependencyGraphQuery>();
        services.AddSingleton(new MermaidDiagramReadabilityThresholds());
        services.AddSingleton<IDiagramPeelCatalogProvider, RepositoryDiagramPeelCatalogProvider>();
        services.AddScoped<DiagramPeelCatalogBootstrapper>();
        services.AddScoped<IInfraEvidenceSnapshotMermaidService, InfraEvidenceSnapshotMermaidService>();
        services.AddScoped<IAuditFrameworkImportService, AuditFrameworkImportService>();
        services.AddScoped<IAuditEvidenceSelectionService, AuditEvidenceSelectionService>();
        services.AddScoped<IAuditControlEvaluationService, AuditControlEvaluationService>();
        services.AddScoped<IAuditEvidenceSnapshotCollectionService, AuditEvidenceSnapshotCollectionService>();
        services.AddScoped<IAuditEvidenceSnapshotVerificationService, AuditEvidenceSnapshotVerificationService>();
        services.AddScoped<IAuditEvidenceSnapshotQueryService, AuditEvidenceSnapshotQueryService>();
        services.AddScoped<IAuditEvidenceFreshnessService, AuditEvidenceFreshnessService>();
        services.AddScoped<IAuditReadinessService, AuditReadinessService>();
        services.AddScoped<IAuditManualEvidenceSubmissionService, AuditManualEvidenceSubmissionService>();
        services.AddScoped<IAuditHybridEvidenceQueryService, AuditHybridEvidenceQueryService>();
        services.AddScoped<IAuditEvidencePackageExportService, AuditEvidencePackageExportService>();
        services.AddScoped<IAuditEvidenceLineageService, AuditEvidenceLineageService>();
        services.AddScoped<ISecurityCrosswalkService, SecurityCrosswalkService>();
        services.AddScoped<IOperationalSecurityFindingIngestService, OperationalSecurityFindingIngestService>();
        services.AddScoped<IPrivilegePathEngine, PrivilegePathEngine>();
        services.AddScoped<IIntendedReachabilityEngine, IntendedReachabilityEngine>();
        services.AddScoped<IToxicCombinationEngine, ToxicCombinationEngine>();
        services.AddScoped<ICapabilityToFlowEngine, CapabilityToFlowEngine>();
        services.AddScoped<ISharedControlBlastRadiusEngine, SharedControlBlastRadiusEngine>();
        services.AddScoped<CoverageEngineeringRecorder>();
        services.AddScoped<SecureNowResourceCoverageArtifact>();
        services.AddScoped<SecureNowCoverageReceiptReader>();
        services.AddAnalyticalCapabilityEngine<IFourRealityDriftEngine, FourRealityDriftEngine>();
        services.AddScoped<SecureNowArchitectPathCarryForwardService>();
        services.AddScoped<ISecureNowArchitectNeighborhoodRunner, SecureNowArchitectNeighborhoodRunner>();
        services.AddScoped<IPathRankingEngine, PathRankingEngine>();
        services.AddScoped<ICutPointAnalysisEngine, CutPointAnalysisEngine>();
        services.AddScoped<ISecurityEvidencePathRoutingSyncService, SecurityEvidencePathRoutingSyncService>();
        services.AddScoped<ISecurityEvidencePathInspectorQueryService, SecurityEvidencePathInspectorQueryService>();
        services.AddSingleton<AttackerSecurityStateBoundedReachabilityExecutionMemoryCache>();
        services.AddScoped<AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader>();
        services.AddScoped<IAttackerSecurityStateBoundedReachabilityExecutionCache,
            AttackerSecurityStateBoundedReachabilityExecutionCache>();
        services.AddScoped<AttackerSecurityStateBoundedReachabilityIncrementalContext>();
        services.AddScoped<IAttackerSecurityStateTraceQueryService, AttackerSecurityStateTraceQueryService>();
        services.AddScoped<ISecurityEvidencePathRankQueryService, SecurityEvidencePathRankQueryService>();
        services.AddScoped<ISecurityEvidencePathReportQueryService, SecurityEvidencePathReportQueryService>();
        services.AddScoped<ISecurityEvidencePathExplanationService, SecurityEvidencePathExplanationService>();
        services.AddScoped<ISecureNowPilotPathDispositionService, SecureNowPilotPathDispositionService>();
        services.AddScoped<ISecureNowInvestigationEffortInputService, SecureNowInvestigationEffortInputService>();
        services.AddScoped<ISecureNowArchitectMetricsQueryService, SecureNowArchitectMetricsQueryService>();
        services.AddScoped<IOperationalSecurityExceptionService, OperationalSecurityExceptionService>();
        services.AddScoped<ISecurityAssetAssertionService, SecurityAssetAssertionService>();
        services.AddScoped<ISecurityAssetAssertionResolver, SecurityAssetAssertionResolver>();
        services.AddScoped<ISecurityDeclaredConnectionService, SecurityDeclaredConnectionService>();
        services.AddScoped<IOperatorInferredConnectionService, OperatorInferredConnectionService>();
        services.AddScoped<ISecureNowQuestionDispositionService, SecureNowQuestionDispositionService>();
        services.AddScoped<IInferenceQuestionnaireItemGenerator, InferenceQuestionnaireItemGenerator>();
        services.AddScoped<IRemediationPatternService, RemediationPatternService>();
        services.AddScoped<IRemediationPatternMatcherService, RemediationPatternMatcherService>();
        services.AddScoped<RemediationInstanceService>();
        services.AddScoped<IRemediationInstanceService>(sp => sp.GetRequiredService<RemediationInstanceService>());
        services.AddScoped<IRemediationOperationalPlanReview>(sp => sp.GetRequiredService<RemediationInstanceService>());
        services.AddScoped<IRemediationPathNarrativeBuilder, RemediationPathNarrativeBuilder>();
        services.AddScoped<IRemediationInstanceQueryService, RemediationInstanceQueryService>();
        services.AddScoped<IRemediationPrioritizationService, RemediationPrioritizationService>();
        services.AddScoped<IRemediationWaveService, RemediationWaveService>();
        services.AddScoped<IRemediationFactoryMetricsService, RemediationFactoryMetricsService>();
        services.AddScoped<IRemediationFactoryWorkbenchQueryService, RemediationFactoryWorkbenchQueryService>();
        services.AddScoped<RemediationPortfolioGraphReader>();
        services.AddScoped<PortfolioUncertainty.IOptimizer, BoundedRemediationPortfolioOptimizer>();
        services.AddScoped<IAuditContinuousReadinessService, AuditContinuousReadinessService>();
        services.AddScoped<IAuditEvaluationFindingHandoffService, AuditEvaluationFindingHandoffService>();
        services.AddScoped<AzureInventorySnapshotPostMaterializeCoordinator>();
        services.AddScoped<IAzureInventorySnapshotPostMaterializeCoordinator>(provider =>
            provider.GetRequiredService<AzureInventorySnapshotPostMaterializeCoordinator>());
        services.AddScoped<IAuditEvidenceSelectorRegistry, AuditEvidenceSelectorRegistry>();
        services.AddScoped<InventoryAuditEvidenceSelector>();
        services.AddScoped<IdentityAuditEvidenceSelector>();
        services.AddScoped<RbacAuditEvidenceSelector>();
        services.AddScoped<NetworkAuditEvidenceSelector>();
        services.AddScoped<DataAuditEvidenceSelector>();
        services.AddScoped<LoggingAuditEvidenceSelector>();
        services.AddScoped<GovernanceAuditEvidenceSelector>();
        services.AddScoped<PostureAuditEvidenceSelector>();
        services.AddScoped<ResilienceAuditEvidenceSelector>();
        services.AddScoped<DefenderAuditEvidenceSelector>();
        services.AddScoped<IAzureInventoryDiffConsumer, AuditContinuousReadinessDiffConsumer>();
        services.AddScoped<IAzureInventoryDiffConsumer, SecureNowArchitectDiffConsumer>();
        services.AddScoped<IStructuredDiagramIngestService, StructuredDiagramIngestService>();
        services.AddScoped<IDiagramInfrastructureReconciliationService, DiagramInfrastructureReconciliationService>();
        services.AddScoped<IInfrastructureDiagramComparisonService, InfrastructureDiagramComparisonService>();
        services.AddScoped<IVisionDiagramIngestService, VisionDiagramIngestService>();
        services.AddScoped<ICloudResourceEvidenceHubService, CloudResourceEvidenceHubService>();
        services.AddScoped<ICloudResourceAuditLineageResolver, CloudResourceAuditLineageResolver>();
        services.AddScoped<ICloudResourceExplorerQueryService, CloudResourceExplorerQueryService>();
        services.AddScoped<IAzureAiWorkloadIdentityBindingsQueryService, AzureAiWorkloadIdentityBindingsQueryService>();
        services.AddScoped<IInfraEvidenceAskEvidenceCollector, InfraEvidenceAskEvidenceCollector>();
        services.AddScoped<IInfraEvidenceAskGroundingService, InfraEvidenceAskGroundingService>();
        services.AddScoped<IBrandAssetService, BrandAssetService>();
        services.AddSingleton<TenantBrandingResolvedProfileCache>();
        services.AddSingleton<ITenantBrandingCacheInvalidator>(static sp =>
            sp.GetRequiredService<TenantBrandingResolvedProfileCache>());
        services.AddScoped<ITenantBrandingService, TenantBrandingService>();
        services.AddScoped<ITenantBrandingAdminService, TenantBrandingAdminService>();
        services.AddSingleton<IBrandedDiagramExportComposer, BrandedDiagramExportComposer>();
        services.AddScoped<IBrandedDiagramExportService, BrandedDiagramExportService>();
        services.AddScoped<ITenantReportBrandingApplyHelper, TenantReportBrandingApplyHelper>();
    }
}
