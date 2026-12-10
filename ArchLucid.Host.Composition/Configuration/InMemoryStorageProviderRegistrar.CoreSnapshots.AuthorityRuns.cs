using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Core.Authority;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Concurrency;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Host.Core.DataConsistency;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Archival;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Coordination.Compare;
using ArchLucid.Persistence.Coordination.Replay;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Orchestration.RunStageOutcomes;
using ArchLucid.Persistence.Queries;

using Azure.Storage.Blobs;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.Configuration;

internal sealed partial class InMemoryStorageProviderRegistrar
{
    internal static void RegisterAuthorityOmissionInMemoryQueryPorts(IServiceCollection services)
    {
        services.AddSingleton<IAuthorityQueryService, InMemoryAuthorityQueryService>();
        services.AddSingleton<IArtifactQueryService, InMemoryArtifactQueryService>();
        services.AddSingleton<IAuthorityPipelineWorkRepository, InMemoryAuthorityPipelineWorkRepository>();
        services.AddSingleton<IAsyncAuthorityPipelineModeResolver, DisabledAsyncAuthorityPipelineModeResolver>();
        services.AddSingleton<IRunStageOutcomesRepository, InMemoryRunStageOutcomesRepository>();
        services.AddScoped<IAuthorityCompareService, AuthorityCompareService>();
        services.AddScoped<IAuthorityReplayService, AuthorityReplayService>();
        HistoricalRevalidationServiceRegistrar.RegisterInMemory(services);
    }

    private static void RegisterAuthorityRuns(IServiceCollection services, IConfiguration configuration)
    {
        RegisterAuthorityOmissionInMemoryQueryPorts(services);
        services.AddScoped<IAuthorityPipelineStagesExecutor, AuthorityPipelineStagesExecutor>();
        services.AddScoped<IAnalysisRecoveryRepository, InMemoryAnalysisRecoveryRepository>();
        services.AddScoped<AuthorityTopologyRuntimeShadow>();
        services.AddScoped<InMemoryPostureObservationLedger>();
        services.AddScoped<IPostureObservationLedger>(static sp => sp.GetRequiredService<InMemoryPostureObservationLedger>());
        services.AddScoped<IPostureBaselineAdoption>(static sp => sp.GetRequiredService<InMemoryPostureObservationLedger>());
        services.AddScoped<IPostureBaselineHistory>(static sp => sp.GetRequiredService<InMemoryPostureObservationLedger>());
        services.AddScoped<AnalysisDependencyConfiguration>();
        services.AddScoped<SecureNowDependencyInputs>();
        services.AddScoped<ISecureNowAnalysisRecoveryJobs, InMemorySecureNowAnalysisRecoveryJobs>();
        services.AddScoped<SecureNowPostureCapture>();
        services.AddScoped<SecureNowPostureTrend>();
        services.AddScoped<IAuthorityCommittedPipelineFinalizer, AuthorityCommittedPipelineFinalizer>();
        services.AddScoped<IAuthorityPipelineStagesExecutionDriver, InlineAuthorityPipelineStagesExecutionDriver>();
        services.AddSingleton<ITenantAuthorityPipelineConcurrencyGate, InMemoryTenantAuthorityPipelineConcurrencyGate>();
        services.AddScoped<AuthorityRunOrchestrator>();
        services.AddScoped<IAuthorityRunOrchestrator, AuthorityRunOrchestrator>();
        services.AddScoped<IDataArchivalCoordinator, DataArchivalCoordinator>();
        services.AddScoped<IAgentTraceOrphanBlobCleanupService>(static sp => new AgentTraceOrphanBlobCleanupService(
            sp.GetRequiredService<IRunRepository>(),
            sp.GetRequiredService<IOptionsMonitor<ArtifactLargePayloadOptions>>(),
            sp.GetService<ITenantRegionalArtifactBlobClients>(),
            sp.GetService<BlobServiceClient>(),
            sp.GetRequiredService<ILogger<AgentTraceOrphanBlobCleanupService>>()));
        HistoricalRevalidationServiceRegistrar.RegisterInMemory(services);
    }
}
