using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.Configuration;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Host.Composition.Tests;

/// <summary>
///     Validates that the composed DI graph can be built with <see cref="ServiceProviderOptions.ValidateOnBuild" /> for
///     each
///     storage provider — catches missing registrations (e.g. <c>IArtifactBlobStore</c> on the InMemory path).
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class StorageProviderDiGraphValidationTests
{
    [Fact]
    public void InMemory_storage_full_composition_validates_on_build()
    {
        IConfiguration configuration = CreateOpenApiLikeInMemoryConfiguration();
        ServiceCollection services = CreateCompositionServices(configuration);
        services.AddHttpContextAccessor();
        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetService<HistoricalCampaignCoordinator>().Should().BeNull();
        scope.ServiceProvider.GetService<SecureNowRelationshipRemovalShadow>().Should().BeNull();
        scope.ServiceProvider.GetRequiredService<HistoricalProductDefectRegistry>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IAzureInventorySnapshotPostMaterializeCoordinator>()
            .Should().BeOfType<AzureInventorySnapshotPostMaterializeCoordinator>();
    }

    /// <summary>
    ///     Phase 2e moved pipeline/advisory consumers onto Core persistence ports. The enricher port resolves from the
    ///     same scoped implementation graph (OpenAPI host startup).
    /// </summary>
    [Fact]
    public void InMemory_storage_resolves_core_and_decisioning_port_compatibility_services()
    {
        IConfiguration configuration = CreateOpenApiLikeInMemoryConfiguration();
        ServiceCollection services = CreateCompositionServices(configuration);
        services.AddHttpContextAccessor();
        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IFindingsSnapshotEvaluationConfidenceEnricher>().Should().NotBeNull();
        scope.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Advisory.Services.IImprovementAdvisorService>()
            .Should()
            .NotBeNull();
        scope.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Advisory.Learning.IRecommendationLearningService>()
            .Should()
            .NotBeNull();
        scope.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Alerts.Simulation.IRuleSimulationService>()
            .Should()
            .NotBeNull();
        scope.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Alerts.IAlertService>()
            .Should()
            .NotBeNull();
        scope.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Governance.PolicyPacks.IEffectiveGovernanceLoader>()
            .Should()
            .NotBeNull();
    }

    /// <summary>
    ///     Sql composition must pass <see cref="ServiceProviderOptions.ValidateScopes" /> — InMemory registers
    ///     <c>ILlmTenantBudgetRepository</c> as singleton, so lifetime bugs like singleton
    ///     <c>IRunScopedLlmBudgetReservationService</c> → scoped SQL budget repo only surface on the Sql path
    ///     (Live E2E nightly). Ctors must not open SQL connections.
    /// </summary>
    [Fact]
    public void Sql_storage_full_composition_validates_on_build()
    {
        IConfiguration configuration = CreateSqlCompositionConfiguration();
        ServiceCollection services = CreateCompositionServices(configuration);
        services.AddHttpContextAccessor();
        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        ServiceProviderOptions options = new() { ValidateOnBuild = true, ValidateScopes = true };
        Action act = () =>
        {
            ServiceProvider provider = services.BuildServiceProvider(options);
            provider.Dispose();
        };

        act.Should().NotThrow();

        // Check registration without constructing replay, whose catalog factory reads the SQL store.
        services.Should().ContainSingle(d => d.ServiceType == typeof(HistoricalCampaignCoordinator))
            .Which.Lifetime.Should().Be(ServiceLifetime.Scoped);
        services.Should().ContainSingle(d => d.ServiceType == typeof(SecureNowRelationshipRemovalShadow))
            .Which.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void Sql_storage_AddArchLucidStorage_registers_sql_connection_abstractions()
    {
        IConfiguration configuration = CreateSqlCompositionConfiguration();
        ServiceCollection services = [];
        services.AddSingleton(typeof(IConfiguration), configuration);
        services.AddLogging();
        _ = services.AddArchLucidStorage(configuration);

        List<ServiceDescriptor> list = services.ToList();
        list.Should().Contain(d => d.ServiceType == typeof(ISqlConnectionFactory));
        list.Should().Contain(d => d.ServiceType == typeof(SqlConnectionFactory));
    }

    private static ServiceCollection CreateCompositionServices(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ServiceCollection services = [];
        services.AddSingleton(typeof(IConfiguration), configuration);
        CompositionTestHostEnvironment hostEnvironment = new(Environments.Development);
        services.AddSingleton<IHostEnvironment>(hostEnvironment);
        services.AddSingleton<IWebHostEnvironment>(hostEnvironment);
        services.AddSingleton<IHostApplicationLifetime, CompositionTestHostApplicationLifetime>();
        services.AddLogging();
        services.AddSingleton<IScopeContextProvider, FixedCompositionScopeContextProvider>();

        return services;
    }

    private static IConfiguration CreateOpenApiLikeInMemoryConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ArchLucid:StorageProvider"] = "InMemory",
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
                    ["RateLimiting:Replay:Light:PermitLimit"] = "100000",
                    ["RateLimiting:Replay:Heavy:PermitLimit"] = "100000",
                    ["LlmCompletionCache:Enabled"] = "false",
                    ["HotPathCache:Enabled"] = "false"
                })
            .Build();
    }

    private static IConfiguration CreateSqlCompositionConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=.;Database=ArchLucidDiGraphTests;Trusted_Connection=True;TrustServerCertificate=True",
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
                    ["RateLimiting:Replay:Light:PermitLimit"] = "100000",
                    ["RateLimiting:Replay:Heavy:PermitLimit"] = "100000",
                    ["LlmCompletionCache:Enabled"] = "false",
                    ["HotPathCache:Enabled"] = "false"
                })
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
