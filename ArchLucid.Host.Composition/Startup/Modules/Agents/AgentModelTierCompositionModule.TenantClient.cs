using ArchLucid.AgentRuntime.FineTuning;
using ArchLucid.AgentRuntime;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Agents;
using ArchLucid.Core.AiProviders;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Resilience;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.AzureOpenAI;
using ArchLucid.Host.Core.Resilience;
using ArchLucid.Host.Core.Startup;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.DependencyInjection;

using IAgentCompletionClient = ArchLucid.AgentRuntime.IAgentCompletionClient;

namespace ArchLucid.Host.Composition.Startup.Modules.Agents;

partial class AgentModelTierCompositionModule
{
    private static void RegisterTenantAzureOpenAiCompletionClientFactory(IServiceCollection services)
    {
        services.AddScoped<ITenantAzureOpenAiCompletionClientFactory, TenantAzureOpenAiCompletionClientFactory>();
        services.AddSingleton<TenantAzureOpenAiCircuitRegistry>();
    }

    private static IAgentCompletionClient ResolveTierCompletionClient(
        IServiceProvider sp,
        LlmModelTier tier,
        IAgentModelTierResolver resolver,
        Guid tenantId,
        ITenantAzureOpenAiCompletionClientFactory tenantFactory,
        TenantAzureOpenAiCircuitRegistry tenantCircuits,
        ScopedInnerAgentCompletionClient primaryHolder,
        CircuitBreakerGate primaryGate,
        string primaryDeployment,
        AzureOpenAiCompletionClientCache clientCache,
        Func<string, string> resolveEffectiveDeployment)
    {
        string tierDeployment = resolver.ResolveDeploymentName(tier);

        TenantAzureOpenAiClientSelection? tenantClient = tenantFactory
            .TryCreateAsync(tenantId, tier.ToString(), tierDeployment, CancellationToken.None)
            .ConfigureAwait(false)
            .GetAwaiter()
            .GetResult();

        if (tenantClient is not null)
        {
            return AgentCompletionAzureScopedChainRegistrar.BuildCustomerCompletionRoute(
                sp, tenantClient, tenantCircuits.Get(tenantId));
        }

        string effectiveDeployment = resolveEffectiveDeployment(tierDeployment);
        bool isPrimaryTierDeployment = string.Equals(
            tierDeployment,
            primaryDeployment,
            StringComparison.OrdinalIgnoreCase);
        bool fineTunedOverride = !string.Equals(
            effectiveDeployment,
            tierDeployment,
            StringComparison.OrdinalIgnoreCase);

        if (isPrimaryTierDeployment && !fineTunedOverride)
        {
            return primaryHolder.Inner;
        }

        AzureOpenAiCompletionClient azureInner = clientCache.GetOrAdd(effectiveDeployment);

        return AgentCompletionPipelineHelpers.BuildAzureOpenAiScopedCompletionChain(
            sp,
            azureInner,
            primaryGate,
            effectiveDeployment);
    }
}
