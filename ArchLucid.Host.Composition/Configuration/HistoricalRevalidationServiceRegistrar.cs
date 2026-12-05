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

/// <summary>SQL-backed selective historical revalidation and assessment-correction persistence (FND-108 / FND-110).</summary>
internal static class HistoricalRevalidationServiceRegistrar
{
    public static void Register(IServiceCollection services)
    {
        services.TryAddScoped<IHistoricalCampaignAuthority, UnconfiguredHistoricalCampaignAuthority>();
        services.TryAddScoped<DenyRecordedReplayAuthority>();
        services.TryAddScoped<IRecordedReplayAuthority>(provider => provider.GetRequiredService<DenyRecordedReplayAuthority>());
        services.AddScoped<IsolatedRecordedReplayWorker>();
        services.AddScoped(provider => new RecordedHistoricalReplay(
            provider.GetRequiredService<IRecordedReplayAuthority>(),
            provider.GetRequiredService<IScopeContextProvider>(),
            provider.GetRequiredService<IAuditService>(),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<RecordedHistoricalReplay>>(),
            provider.GetRequiredService<IsolatedRecordedReplayWorker>(),
            Array.Empty<RecordedReplayImage>()));
        services.AddScoped<HistoricalCampaignCoordinator>();
        services.AddScoped<IAssessmentCorrectionSupersessionStore, SqlAssessmentCorrectionSupersessionStore>();
        services.AddScoped<AssessmentCorrectionSupersessionRecorder>();
    }
}