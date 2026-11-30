using System.Text.Json;
using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class MaliciousDependencyScheduledAssessWorkerTests
{
    private static MaliciousDependencyAuthorizedEvidenceRequest Request()
    {
        MaliciousDependencyObservationScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "resource", "generation", "dotnet");
        return new(scope, [], TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task Disabled_scheduler_never_invokes_configured_scope()
    {
        var request = Request() with { Artifacts = [new("npm-package-lock", "{}", "evidence-1", DateTimeOffset.UtcNow)] };
        using var provider = new ServiceCollection().BuildServiceProvider();
        var config = Configuration(new Dictionary<string, string?>
        {
            ["SecureNow:RuntimeTelemetry:DependencyAssessSchedulerEnabled"] = "false",
            ["SecureNow:RuntimeTelemetry:Scopes:" + RuntimeTelemetryProvisioning.ScopeKey(
                new RuntimeObservationRequest(request.Scope.TenantId, request.Scope.WorkspaceId, request.Scope.ProjectId,
                    request.Scope.ResourceId, request.Scope.DeploymentGeneration, request.Scope.RuntimeFamily)) +
                ":ScheduledDependencyAssessJson"] = JsonSerializer.Serialize(request)
        });
        using var worker = new MaliciousDependencyScheduledAssessWorker(config,
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MaliciousDependencyScheduledAssessWorker>.Instance);
        await worker.SweepAsync(default);
    }

    [Fact]
    public async Task Over_limit_configuration_is_ignored()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var entries = new Dictionary<string, string?>();
        for (int i = 0; i < 33; i++)
        {
            var request = Request() with { Artifacts = [new("npm-package-lock", "{}", "evidence-" + i, DateTimeOffset.UtcNow)] };
            entries["SecureNow:RuntimeTelemetry:Scopes:scope-" + i + ":ScheduledDependencyAssessJson"] =
                JsonSerializer.Serialize(request);
        }

        using var worker = new MaliciousDependencyScheduledAssessWorker(Configuration(entries),
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MaliciousDependencyScheduledAssessWorker>.Instance);
        await worker.SweepAsync(default);
    }

  [Fact]
    public async Task Cancellation_propagates()
    {
        var request = Request() with { Artifacts = [new("npm-package-lock", "{}", "evidence-1", DateTimeOffset.UtcNow)] };
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var worker = new MaliciousDependencyScheduledAssessWorker(Configuration(new Dictionary<string, string?>
        {
            ["SecureNow:RuntimeTelemetry:Scopes:" + RuntimeTelemetryProvisioning.ScopeKey(
                new RuntimeObservationRequest(request.Scope.TenantId, request.Scope.WorkspaceId, request.Scope.ProjectId,
                    request.Scope.ResourceId, request.Scope.DeploymentGeneration, request.Scope.RuntimeFamily)) +
                ":ScheduledDependencyAssessJson"] = JsonSerializer.Serialize(request)
        }), provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MaliciousDependencyScheduledAssessWorker>.Instance);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => worker.SweepAsync(new CancellationToken(true)));
    }

    private static IConfiguration Configuration(Dictionary<string, string?> entries)
    {
        entries.TryAdd("SecureNow:RuntimeTelemetry:Enabled", "true");
        entries.TryAdd("SecureNow:RuntimeTelemetry:DependencyAssessSchedulerEnabled", "true");
        return new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
    }
}