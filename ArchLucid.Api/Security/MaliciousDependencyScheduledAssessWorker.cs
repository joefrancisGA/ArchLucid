using System.Text.Json;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.InfraEvidence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Api.Security;

/// <summary>Opt-in scheduled assess-ingest for authorized CI or cached dependency artifacts.</summary>
internal sealed class MaliciousDependencyScheduledAssessWorker(
    IConfiguration config,
    IServiceScopeFactory scopes,
    ILogger<MaliciousDependencyScheduledAssessWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromMinutes(2));
        do
        {
            if (RuntimeTelemetryProvisioning.Enabled(config) &&
                bool.TryParse(config["SecureNow:RuntimeTelemetry:DependencyAssessSchedulerEnabled"],
                    out bool enabled) && enabled)
                await SweepAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task SweepAsync(CancellationToken ct)
    {
        IConfigurationSection root = config.GetSection("SecureNow:RuntimeTelemetry:Scopes");
        foreach (IConfigurationSection candidate in root.GetChildren().Take(32))
        {
            ct.ThrowIfCancellationRequested();
            string? json = candidate["ScheduledDependencyAssessJson"];
            if (json is not { Length: > 0 and <= 524288 })
                continue;

            try
            {
                MaliciousDependencyAuthorizedEvidenceRequest? request =
                    JsonSerializer.Deserialize<MaliciousDependencyAuthorizedEvidenceRequest>(json);
                if (request?.Scope is null || request.Artifacts.Count == 0)
                    continue;

                ScopeContext scope = new()
                {
                    TenantId = request.Scope.TenantId,
                    WorkspaceId = request.Scope.WorkspaceId,
                    ProjectId = request.Scope.ProjectId,
                };
                await using AsyncServiceScope services = scopes.CreateAsyncScope();
                IMaliciousDependencyAuthorizedEvidenceService assess = services.ServiceProvider
                    .GetRequiredService<IMaliciousDependencyAuthorizedEvidenceService>();
                MaliciousDependencyAuthorizedEvidenceResult result = await assess.AssessIngestAsync(
                    scope,
                    request,
                    SecureNowArchitectConstants.SystemActorId,
                    ct);
                if (result.CatalogAvailable && result.ActionableFindingCount > 0 && result.IngestedFindingCount == 0)
                    logger.LogWarning("Malicious dependency scheduled assess produced findings without ingest.");
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                logger.LogWarning("Malicious dependency scheduled assess payload invalid ({FailureType}).",
                    ex.GetType().Name);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Malicious dependency scheduled assess failed ({FailureType}).", ex.GetType().Name);
            }
        }
    }
}
