using ArchLucid.AgentRuntime;
using ArchLucid.Contracts.Diagnostics;
using ArchLucid.Core.Configuration;
using ArchLucid.Host.Composition.Services;
using ArchLucid.Host.Composition.Services.Probes;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Host.Composition.Tests.Services;

[Trait("Suite", "Core")]
public sealed class WorkspaceAiFallbackLiveCompletionProbeTests
{
    [Fact]
    public async Task TryProbeAfterPrimaryFailureAsync_disabled_returns_false_without_check()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ArchLucid:FallbackLlm:Enabled"] = "false",
                })
            .Build();

        List<WorkspaceAiAvailabilityCheckRow> checks = [];
        Dictionary<string, string> debug = new(StringComparer.Ordinal);

        bool ok = await WorkspaceAiFallbackLiveCompletionProbe.TryProbeAfterPrimaryFailureAsync(
            configuration,
            NullLogger<AzureOpenAiCompletionClient>.Instance,
            checks,
            debug,
            CancellationToken.None);

        ok.Should().BeFalse();
        checks.Should().BeEmpty();
        debug["fallbackLlmEnabled"].Should().Be("False");
    }

    [Fact]
    public async Task TryProbeAfterPrimaryFailureAsync_enabled_without_endpoints_adds_failed_check()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ArchLucid:FallbackLlm:Enabled"] = "true",
                })
            .Build();

        List<WorkspaceAiAvailabilityCheckRow> checks = [];
        Dictionary<string, string> debug = new(StringComparer.Ordinal);

        bool ok = await WorkspaceAiFallbackLiveCompletionProbe.TryProbeAfterPrimaryFailureAsync(
            configuration,
            NullLogger<AzureOpenAiCompletionClient>.Instance,
            checks,
            debug,
            CancellationToken.None);

        ok.Should().BeFalse();
        debug["fallbackLlmEnabled"].Should().Be("True");
        checks.Should().Contain(row =>
            row.Name == "azure_openai_fallback_live_completion_probe" && row.Status == "failed");
    }
    [Theory]
    [InlineData(1, true, 1, false)]
    [InlineData(2, true, 2, false)]
    [InlineData(0, false, 3, false)]
    [InlineData(0, false, 1, true)]
    public async Task TryProbeAfterPrimaryFailureAsync_checks_fallbacks_in_order(
        int successfulAttempt,
        bool expectedSuccess,
        int expectedAttempts,
        bool cancelAfterFirst)
    {
        Dictionary<string, string?> settings = new()
        {
            ["ArchLucid:FallbackLlm:Enabled"] = "true",
        };
        for (int index = 0; index < 3; index++)
        {
            string prefix = $"ArchLucid:FallbackLlm:Endpoints:{index}";
            settings[$"{prefix}:Endpoint"] = $"https://fallback-{index}.example.invalid";
            settings[$"{prefix}:DeploymentName"] = $"fallback-{index}";
            settings[$"{prefix}:UseManagedIdentity"] = "true";
        }
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        List<WorkspaceAiAvailabilityCheckRow> checks = [];
        Dictionary<string, string> debug = new(StringComparer.Ordinal);
        List<string> visited = [];
        using CancellationTokenSource budget = new();

        bool succeeded = await WorkspaceAiFallbackLiveCompletionProbe.TryProbeAfterPrimaryFailureAsync(
            configuration,
            NullLogger<AzureOpenAiCompletionClient>.Instance,
            checks,
            debug,
            budget.Token,
            ProbeEndpointAsync);

        succeeded.Should().Be(expectedSuccess);
        visited.Should().Equal(Enumerable.Range(0, expectedAttempts).Select(index => $"fallback-{index}"));
        checks.Should().ContainSingle().Which.Status.Should().Be(expectedSuccess ? "ok" : "failed");
        debug["fallbackProbeDeploymentName"].Should().Be(visited[^1]);
        if (expectedSuccess)
        {
            debug["probeDeploymentName"].Should().Be(visited[^1]);
            debug["probeUsedFallback"].Should().Be("true");
        }

        Task<WorkspaceAiLiveCompletionProbeResult> ProbeEndpointAsync(
            FallbackLlmResolvedEndpoint endpoint,
            CancellationToken cancellationToken)
        {
            cancellationToken.Should().Be(budget.Token);
            visited.Add(endpoint.DeploymentName);
            if (cancelAfterFirst)
                budget.Cancel();
            return Task.FromResult(visited.Count == successfulAttempt
                ? WorkspaceAiLiveCompletionProbeResult.Ok(endpoint.DeploymentName, "test-model", "{}")
                : WorkspaceAiLiveCompletionProbeResult.Failed(endpoint.DeploymentName, "Test endpoint unavailable."));
        }
    }

}
