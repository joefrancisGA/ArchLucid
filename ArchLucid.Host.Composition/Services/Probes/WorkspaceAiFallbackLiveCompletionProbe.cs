using ArchLucid.AgentRuntime;
using ArchLucid.Contracts.Diagnostics;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Host.Composition.Services.Probes;

/// <summary>Same-family FallbackLlm live completion probe used when the primary managed-platform probe fails.</summary>
internal static class WorkspaceAiFallbackLiveCompletionProbe
{
    internal static async Task<bool> TryProbeAfterPrimaryFailureAsync(
        IConfiguration configuration,
        ILogger<AzureOpenAiCompletionClient> completionClientLogger,
        List<WorkspaceAiAvailabilityCheckRow> checks,
        Dictionary<string, string> debug,
        CancellationToken cancellationToken,
        Func<FallbackLlmResolvedEndpoint, CancellationToken, Task<WorkspaceAiLiveCompletionProbeResult>>? probeEndpoint = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(completionClientLogger);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(debug);

        string? enabledRaw = configuration[$"{FallbackLlmOptions.SectionName}:Enabled"];
        bool enabled = string.Equals(enabledRaw, "true", StringComparison.OrdinalIgnoreCase);

        FallbackLlmOptions fallbackOpts =
            configuration.GetSection(FallbackLlmOptions.SectionName).Get<FallbackLlmOptions>()
            ?? new FallbackLlmOptions();
        fallbackOpts.Enabled = enabled || fallbackOpts.Enabled;

        debug["fallbackLlmEnabled"] = fallbackOpts.Enabled.ToString();

        if (!fallbackOpts.Enabled)
            return false;

        IReadOnlyList<FallbackLlmResolvedEndpoint> endpoints;

        try
        {
            endpoints = FallbackLlmConfigurationResolver.ResolveOrderedEndpoints(fallbackOpts);
        }
        catch (InvalidOperationException ex)
        {
            checks.Add(
                new WorkspaceAiAvailabilityCheckRow
                {
                    Name = "azure_openai_fallback_live_completion_probe",
                    Status = "failed",
                    Detail = ex.Message,
                });

            return false;
        }

        if (endpoints.Count == 0)
            return false;

        probeEndpoint ??= (endpoint, token) => ProbeEndpointAsync(endpoint, completionClientLogger, token);
        WorkspaceAiLiveCompletionProbeResult? lastProbe = null;
        foreach (FallbackLlmResolvedEndpoint endpoint in endpoints)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            debug["fallbackProbeDeploymentName"] = endpoint.DeploymentName;
            debug["fallbackProbeEndpointHost"] = WorkspaceAiAvailabilityProbeResponses.TryHost(endpoint.Endpoint);
            debug["fallbackProbeUseManagedIdentity"] = endpoint.UseManagedIdentity.ToString();
            lastProbe = await probeEndpoint(endpoint, cancellationToken).ConfigureAwait(false);
            if (lastProbe.Succeeded)
                break;
        }

        bool succeeded = lastProbe?.Succeeded == true;
        checks.Add(
            new WorkspaceAiAvailabilityCheckRow
            {
                Name = "azure_openai_fallback_live_completion_probe",
                Status = succeeded ? "ok" : "failed",
                Detail = lastProbe?.Detail ?? "The probe budget ended before a fallback endpoint could be checked.",
            });

        if (!succeeded)
            return false;

        WorkspaceAiLiveCompletionCheckProbe.AppendProbeMetadata(debug, lastProbe!);
        debug["probeUsedFallback"] = "true";
        return true;
    }

    private static async Task<WorkspaceAiLiveCompletionProbeResult> ProbeEndpointAsync(
        FallbackLlmResolvedEndpoint endpoint,
        ILogger<AzureOpenAiCompletionClient> logger,
        CancellationToken cancellationToken)
    {
        using AzureOpenAiCompletionClient? client = WorkspaceAiLiveCompletionProbe.TryCreateFallbackClient(endpoint, logger);
        if (client is null)
        {
            return WorkspaceAiLiveCompletionProbeResult.Failed(
                endpoint.DeploymentName, "Fallback Azure OpenAI client could not be created from configuration.");
        }

        return await WorkspaceAiLiveCompletionProbe.RunAsync(client, endpoint.DeploymentName, cancellationToken)
            .ConfigureAwait(false);
    }
}
