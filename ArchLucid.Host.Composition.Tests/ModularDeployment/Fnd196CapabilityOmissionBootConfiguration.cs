using ArchLucid.TestSupport;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Host.Composition.Tests.ModularDeployment;

internal static class Fnd196CapabilityOmissionBootConfiguration
{
    internal static IConfiguration Create()
    {
        Dictionary<string, string?> settings = new()
        {
            ["Hosting:Role"] = "Api",
            ["ArchLucid:StorageProvider"] = "InMemory",
            ["ConnectionStrings:ArchLucid"] = InMemoryStartupSqlConnectionStringSentinel.Value,
            ["AgentExecution:Mode"] = "Simulator",
            ["AzureOpenAI:Endpoint"] = "",
            ["AzureOpenAI:ApiKey"] = "",
            ["AzureOpenAI:DeploymentName"] = "",
            ["AzureOpenAI:EmbeddingDeploymentName"] = "",
            ["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = "false",
            ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
            ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
            ["RateLimiting:Expensive:PermitLimit"] = "100000",
            ["RateLimiting:Expensive:WindowMinutes"] = "1",
            ["LlmCompletionCache:Enabled"] = "false",
            ["HotPathCache:Enabled"] = "false",
            ["ArchLucid:ContentSafety:AllowNullGuardInDevelopment"] = "true",
            ["Demo:Enabled"] = "false",
            ["ArchLucid:Composition:AuthorityCapabilityOmitted"] = "true",
        };

        return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
    }
}