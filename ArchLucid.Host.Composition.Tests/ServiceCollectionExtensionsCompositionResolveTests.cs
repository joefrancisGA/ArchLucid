using System.Reflection;

using ArchLucid.AgentRuntime;
using ArchLucid.AgentRuntime.Safety;
using ArchLucid.Application.Agents.IaC;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Planning;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Safety;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Retrieval.Embedding;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.Tests;

/// <summary>
///     Builds a real <see cref="ServiceProvider" /> after composition to execute registration lambdas in
///     <c>ArchLucid.Host.Composition</c> (not covered by registration-only tests).
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ServiceCollectionExtensionsCompositionResolveTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task AddArchLucidApplicationServices_RealAzure_resolves_scoped_IAgentCompletionClient()
    {
        IConfiguration configuration = CreateRealAzureCompositionConfiguration(false);
        ServiceCollection services = CreateCoreServices(configuration);

        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        await using ServiceProvider provider = services.BuildServiceProvider();

        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        IAgentCompletionClient client = scope.ServiceProvider.GetRequiredService<IAgentCompletionClient>();

        client.Should().NotBeNull();
        client.Should().BeOfType<CostGuardrailInterceptor>();
        DecoratorChainContains<CircuitBreakingAgentCompletionClient>(client).Should().BeTrue(
            "the Azure completion pipeline wraps telemetry/budget layers with a circuit breaker");
    }

    [Fact]
    public async Task AddArchLucidApplicationServices_resolves_ai_batch_b_services()
    {
        IConfiguration configuration = CreateSimulatorCompositionDictionaryConfiguration();
        ServiceCollection services = CreateCoreServices(configuration);
        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IFindingIacStubGenerator>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IArchitectureRequestDraftService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IArchitectureOverviewRewriteService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IClarificationAnswerRephraseService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IArchitectureSynthesisKernel>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IPreCommitGovernanceBlockExplainer>().Should().NotBeNull();
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task
        AddArchLucidApplicationServices_RealAzure_with_FallbackLlm_resolves_FallbackAgentCompletionClient()
    {
        IConfiguration configuration = CreateRealAzureCompositionConfiguration(true);
        ServiceCollection services = CreateCoreServices(configuration);

        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        await using ServiceProvider provider = services.BuildServiceProvider();

        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        IAgentCompletionClient client = scope.ServiceProvider.GetRequiredService<IAgentCompletionClient>();

        client.Should().BeOfType<CostGuardrailInterceptor>();
        DecoratorChainContains<FallbackAgentCompletionClient>(client).Should().BeTrue();
    }

    [Fact]
    public void AddArchLucidApplicationServices_throws_when_FallbackLlm_enabled_but_incomplete()
    {
        Dictionary<string, string?> data = CreateRealAzureCompositionDictionary(true);
        data["ArchLucid:FallbackLlm:ApiKey"] = "";
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration);

        Action act = () => _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ArchLucid:FallbackLlm*");
    }

    [Fact]
    public void AddArchLucidApplicationServices_resolves_NullContentSafetyGuard_when_safety_disabled_by_default()
    {
        IConfiguration configuration = CreateRealAzureCompositionConfiguration(false);
        ServiceCollection services = CreateCoreServices(configuration);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IContentSafetyGuard guard = provider.GetRequiredService<IContentSafetyGuard>();

        guard.Should().BeOfType<NullContentSafetyGuard>();
    }

    [Fact]
    public async Task AddArchLucidApplicationServices_resolves_stub_content_safety_guard_when_enabled()
    {
        Dictionary<string, string?> data = CreateRealAzureCompositionDictionary(false);
        data["ArchLucid:ContentSafety:Enabled"] = "true";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        await using ServiceProvider provider = services.BuildServiceProvider();
        IContentSafetyGuard guard = provider.GetRequiredService<IContentSafetyGuard>();

        guard.Should().BeOfType<ContentSafetyEnabledButUnconfiguredGuard>();

        Func<Task> act = async () => await guard.CheckInputAsync("hello", CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*ArchLucid:ContentSafety*");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_resolves_CircuitBreakingContentSafetyGuard_when_enabled_with_endpoint_and_key()
    {
        Dictionary<string, string?> data = CreateRealAzureCompositionDictionary(false);
        data["ArchLucid:ContentSafety:Enabled"] = "true";
        data["ArchLucid:ContentSafety:Endpoint"] = "https://unit-test.cognitiveservices.azure.com/";
        data["ArchLucid:ContentSafety:ApiKey"] = "placeholder-key-not-used-in_this_test";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IContentSafetyGuard guard = provider.GetRequiredService<IContentSafetyGuard>();

        // AzureContentSafetyGuard is the inner implementation; host composition registers the circuit-breaking decorator.
        guard.Should().BeOfType<CircuitBreakingContentSafetyGuard>();
    }

    [Fact]
    public async Task
        AddArchLucidApplicationServices_Simulator_resolves_IArchitectureRunCommitOrchestrator_as_AuthorityDriven()
    {
        // ADR 0030 PR A3 (2026-04-24): RunCommitPathSelector + LegacyRunCommitPathOptions were retired.
        // The authority-driven orchestrator is the single implementation behind IArchitectureRunCommitOrchestrator.
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(CreateSimulatorCompositionDictionary())
            .Build();
        ServiceCollection services = CreateCoreServices(configuration);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        IArchitectureRunCommitOrchestrator orchestrator =
            scope.ServiceProvider.GetRequiredService<IArchitectureRunCommitOrchestrator>();

        orchestrator.Should().BeOfType<AuthorityDrivenArchitectureRunCommitOrchestrator>();
    }

    [Fact]
    public void AddArchLucidApplicationServices_production_host_throws_when_content_safety_credentials_missing()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration, Environments.Production);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();

        Action act = () => _ = provider.GetRequiredService<IContentSafetyGuard>();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ArchLucid:ContentSafety:Endpoint*");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_production_host_resolves_CircuitBreakingContentSafetyGuard_when_managed_identity_configured()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        data["ArchLucid:ContentSafety:Endpoint"] = "https://unit-test.cognitiveservices.azure.com/";
        data["ArchLucid:ContentSafety:AuthenticationMode"] = "ManagedIdentity";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration, Environments.Production);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IContentSafetyGuard guard = provider.GetRequiredService<IContentSafetyGuard>();

        guard.Should().BeOfType<CircuitBreakingContentSafetyGuard>();
    }

    [Fact]
    public void AddArchLucidApplicationServices_production_host_sets_FailClosedOnSdkError_for_content_safety_options()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        data["ArchLucid:ContentSafety:Endpoint"] = "https://unit-test.cognitiveservices.azure.com/";
        data["ArchLucid:ContentSafety:ApiKey"] = "placeholder-key-not-used-in_this_test";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration, Environments.Production);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IOptionsMonitor<ContentSafetyOptions> monitor =
            provider.GetRequiredService<IOptionsMonitor<ContentSafetyOptions>>();

        monitor.CurrentValue.FailClosedOnSdkError.Should().BeTrue();
    }

    [Fact]
    public void AddArchLucidApplicationServices_development_host_throws_when_null_guard_disallowed_and_safety_disabled()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        data["ArchLucid:ContentSafety:Enabled"] = "false";
        data["ArchLucid:ContentSafety:AllowNullGuardInDevelopment"] = "false";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration, Environments.Development);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();

        Action act = () => _ = provider.GetRequiredService<IContentSafetyGuard>();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*AllowNullGuardInDevelopment*");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_archlucid_environment_production_throws_when_content_safety_credentials_missing()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        data["ARCHLUCID_ENVIRONMENT"] = "Production";

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        ServiceCollection services = CreateCoreServices(configuration, Environments.Development);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();

        Action act = () => _ = provider.GetRequiredService<IContentSafetyGuard>();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ArchLucid:ContentSafety:Endpoint*");
    }

    [Fact]
    public void AddArchLucidApplicationServices_simulator_post_configures_fake_local_embedding_dimension()
    {
        IConfiguration configuration = CreateSimulatorCompositionDictionaryConfiguration();
        ServiceCollection services = CreateCoreServices(configuration);
        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IEmbeddingModelIdentity identity = provider.GetRequiredService<IEmbeddingModelIdentity>();

        identity.ModelId.Should().Be("fake-local");
        identity.ExpectedDimension.Should().Be(32);
    }

    [Fact]
    public void AddArchLucidApplicationServices_azure_embeddings_post_configures_expected_dimension_1536()
    {
        IConfiguration configuration = CreateAzureEmbeddingsCompositionConfiguration();
        ServiceCollection services = CreateCoreServices(configuration);
        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IEmbeddingModelIdentity identity = provider.GetRequiredService<IEmbeddingModelIdentity>();

        identity.ModelId.Should().Be("text-embedding-3-small");
        identity.ExpectedDimension.Should().Be(1536);
    }

    private static IConfiguration CreateAzureEmbeddingsCompositionConfiguration()
    {
        Dictionary<string, string?> data = CreateSimulatorCompositionDictionary();
        data["AzureOpenAI:Endpoint"] = "https://unit-test.openai.azure.com/";
        data["AzureOpenAI:ApiKey"] = "unit-test-key";
        data["AzureOpenAI:EmbeddingDeploymentName"] = "text-embedding-3-small";

        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    private static ServiceCollection CreateCoreServices(IConfiguration configuration)
    {
        return CreateCoreServices(configuration, Environments.Development);
    }

    private static ServiceCollection CreateCoreServices(IConfiguration configuration, string hostEnvironmentName)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ServiceCollection services = [];
        services.AddSingleton(typeof(IConfiguration), configuration);
        services.AddSingleton<IHostEnvironment>(new CompositionTestHostEnvironment(hostEnvironmentName));
        services.AddLogging(static b => b.AddDebug());
        services.AddHttpContextAccessor();
        services.AddSingleton<IScopeContextProvider, FixedCompositionScopeContextProvider>();

        return services;
    }

    private static IConfiguration CreateRealAzureCompositionConfiguration(bool fallbackLlmEnabled)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(CreateRealAzureCompositionDictionary(fallbackLlmEnabled))
            .Build();
    }

    private static Dictionary<string, string?> CreateRealAzureCompositionDictionary(bool fallbackLlmEnabled)
    {
        Dictionary<string, string?> data = new()
        {
            ["Hosting:Role"] = "Api",
            ["ConnectionStrings:ArchLucid"] =
                "Server=localhost;Database=ArchLucidCompositionResolveTests;Trusted_Connection=True;TrustServerCertificate=True",
            ["ArchLucid:StorageProvider"] = "InMemory",
            ["AgentExecution:Mode"] = "Real",
            ["AzureOpenAI:Endpoint"] = "https://primary-unit-test.openai.azure.com/",
            ["AzureOpenAI:ApiKey"] = "primary-test-key",
            ["AzureOpenAI:DeploymentName"] = "gpt-primary-test",
            ["AzureOpenAI:EmbeddingDeploymentName"] = "",
            ["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = "false",
            ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
            ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
            ["RateLimiting:Expensive:PermitLimit"] = "100000",
            ["RateLimiting:Expensive:WindowMinutes"] = "1",
            ["LlmCompletionCache:Enabled"] = "false"
        };

        if (!fallbackLlmEnabled) return data;

        data["ArchLucid:FallbackLlm:Enabled"] = "true";
        data["ArchLucid:FallbackLlm:Endpoint"] = "https://fallback-unit-test.openai.azure.com/";
        data["ArchLucid:FallbackLlm:ApiKey"] = "fallback-test-key";
        data["ArchLucid:FallbackLlm:DeploymentName"] = "gpt-fallback-test";

        return data;
    }

    /// <summary>True if <paramref name="node" /> is <typeparamref name="T" /> or holds it in any non-public <see cref="IAgentCompletionClient" /> field (e.g. _inner, _primary).</summary>
    private static bool DecoratorChainContains<T>(object? node) where T : class
    {
        if (node is T) return true;

        return node is not null && (from field in node.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic) where typeof(IAgentCompletionClient).IsAssignableFrom(field.FieldType) select field.GetValue(node)).OfType<object>().Any(next => DecoratorChainContains<T>(next));
    }

    private static Dictionary<string, string?> CreateSimulatorCompositionDictionary()
    {
        return new Dictionary<string, string?>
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
            ["HotPathCache:Enabled"] = "false"
        };
    }

    private static IConfiguration CreateSimulatorCompositionDictionaryConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(CreateSimulatorCompositionDictionary())
            .Build();
    }

    private sealed class FixedCompositionScopeContextProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope()
        {
            return new ScopeContext
            {
                TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333")
            };
        }
    }
}
