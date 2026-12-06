using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.HistoricalRevalidation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Host.Composition.Configuration;

/// <summary>Selective historical revalidation and assessment-correction services (FND-108 / FND-110).</summary>
internal static class HistoricalRevalidationServiceRegistrar
{
    public static void RegisterSql(IServiceCollection services)
    {
        services.AddScoped<IHistoricalProductDefectStore, SqlHistoricalProductDefectStore>();
        RegisterSelectiveCampaignStack(services);
        // Campaign execution depends on SQL historical impact and campaign storage.
        services.AddScoped<HistoricalCampaignCoordinator>();
        services.AddScoped<IAssessmentCorrectionSupersessionStore, SqlAssessmentCorrectionSupersessionStore>();
        RegisterCorrectionReadServices(services);
    }

    public static void RegisterInMemory(IServiceCollection services)
    {
        services.AddSingleton<IHistoricalProductDefectStore, InMemoryHistoricalProductDefectStore>();
        services.AddSingleton<IAssessmentCorrectionSupersessionStore, InMemoryAssessmentCorrectionSupersessionStore>();
        RegisterCorrectionReadServices(services);
        RegisterSelectiveCampaignStack(services);
    }

    private static void RegisterCorrectionReadServices(IServiceCollection services)
    {
        services.AddScoped<AssessmentCorrectionSupersessionRecorder>();
        services.AddScoped<AssessmentCorrectionStatusService>();
    }

    private static void RegisterSelectiveCampaignStack(IServiceCollection services)
    {
        services.AddScoped<HistoricalProductDefectRegistry>();
        services.AddScoped<HistoricalProductDefectReplayImageCatalog>();
        services.TryAddScoped<IHistoricalCampaignAuthority, HistoricalProductDefectCampaignAuthority>();
        services.TryAddScoped<DenyRecordedReplayAuthority>();
        services.TryAddScoped<IRecordedReplayAuthority>(provider => provider.GetRequiredService<DenyRecordedReplayAuthority>());
        services.AddScoped<IsolatedRecordedReplayWorker>();
        services.AddScoped(CreateRecordedHistoricalReplay);
    }

    private static RecordedHistoricalReplay CreateRecordedHistoricalReplay(IServiceProvider provider)
    {
        HistoricalProductDefectReplayImageCatalog catalog =
            provider.GetRequiredService<HistoricalProductDefectReplayImageCatalog>();
        IReadOnlyList<RecordedReplayImage> approvedImages =
            catalog.ListApprovedAsync(CancellationToken.None).GetAwaiter().GetResult();

        return new RecordedHistoricalReplay(
            provider.GetRequiredService<IRecordedReplayAuthority>(),
            provider.GetRequiredService<IScopeContextProvider>(),
            provider.GetRequiredService<IAuditService>(),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<RecordedHistoricalReplay>>(),
            provider.GetRequiredService<IsolatedRecordedReplayWorker>(),
            approvedImages);
    }
}