using ArchLucid.Core.Scoping;
using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Evidence;
using ArchLucid.Application.Integrations;
using ArchLucid.Core.ProductCapability;
using ArchLucid.Core.ProductLine;
using ArchLucid.Application.Value;
using ArchLucid.ArtifactSynthesis.Docx;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Decisioning.Hosting;
using ArchLucid.Host.Composition.Caching;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.KnowledgeGraph.Caching;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Host.Core.ProductLine;
using ArchLucid.Host.Core.Startup;
using ArchLucid.Host.Core.Services;
using ArchLucid.Retrieval.Indexing;
using ArchLucid.Persistence.Coordination.Retrieval;
using ArchLucid.Persistence.Value;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using StackExchange.Redis;

namespace ArchLucid.Host.Composition.Tests;

/// <summary>
///     Exercises <see cref="ServiceCollectionExtensions.AddArchLucidApplicationServices" /> for each
///     <see cref="ArchLucidHostingRole" /> so composition registration branches (worker vs API vs combined)
///     contribute to line coverage without starting Kestrel.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ServiceCollectionExtensionsRegistrationTests
{
    [Theory]
    [InlineData(ArchLucidHostingRole.Api)]
    [InlineData(ArchLucidHostingRole.Worker)]
    [InlineData(ArchLucidHostingRole.Combined)]
    public void AddArchLucidApplicationServices_does_not_throw_for_hosting_role(ArchLucidHostingRole role)
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(role);
        ServiceCollection services = [];

        Action act = () => _ = services.AddArchLucidApplicationServices(configuration, role);

        act.Should().NotThrow();
    }

    [Fact]
    public void CosmosGraphSnapshotOutboxHostedService_is_not_registered_when_GraphSnapshotsEnabled_is_false()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Combined,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Combined);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService) &&
            d.ImplementationType == typeof(CosmosGraphSnapshotOutboxHostedService));

        registered.Should().BeFalse(
            "CosmosGraphSnapshotOutboxHostedService must not start when CosmosDb:GraphSnapshotsEnabled=false " +
            "because CosmosGraphSnapshotRepository is not registered and the processor would throw on every poll");
    }

    [Fact]
    public void CosmosGraphSnapshotOutboxHostedService_is_registered_when_Sql_and_GraphSnapshotsEnabled()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Combined,
            graphSnapshotsEnabled: true);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Combined);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService) &&
            d.ImplementationType == typeof(CosmosGraphSnapshotOutboxHostedService));

        registered.Should().BeTrue(
            "CosmosGraphSnapshotOutboxHostedService must be registered when StorageProvider=Sql and CosmosDb:GraphSnapshotsEnabled=true");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_Api_role_registers_graph_projection_cache_invalidation_subscriber_when_projection_redis_enabled()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:Backend"] = "Distributed",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:RedisConnectionString"] = "localhost:6379",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = "false",
                    ["LlmCompletionCache:Enabled"] = "false",
                    ["HotPathCache:Enabled"] = "false",
                })
            .Build();
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(GraphProjectionCacheInvalidationSubscriberHostedService));

        registered.Should().BeTrue(
            "every Api replica with distributed graph projection cache must subscribe to Redis invalidations");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_Api_role_registers_graph_projection_cache_invalidation_subscriber_when_llm_distributed_cache_already_registered()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:Backend"] = "Distributed",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:RedisConnectionString"] = "localhost:6379",
                    ["LlmCompletionCache:Enabled"] = "true",
                    ["LlmCompletionCache:Provider"] = "Distributed",
                    ["LlmCompletionCache:RedisConnectionString"] = "localhost:6379",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = "false",
                    ["HotPathCache:Enabled"] = "false",
                })
            .Build();
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(GraphProjectionCacheInvalidationSubscriberHostedService));

        registered.Should().BeTrue(
            "distributed LLM completion cache must not skip graph projection Redis invalidation pub/sub");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_Api_role_registers_graph_projection_invalidation_when_connection_multiplexer_pre_registered()
    {
        ServiceCollection services = [];
        services.AddSingleton(Mock.Of<IConnectionMultiplexer>());

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:Backend"] = "Distributed",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:RedisConnectionString"] = "localhost:6379",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = "false",
                    ["LlmCompletionCache:Enabled"] = "false",
                    ["HotPathCache:Enabled"] = "false",
                })
            .Build();

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(GraphProjectionCacheInvalidationSubscriberHostedService));

        registered.Should().BeTrue(
            "pre-registered IConnectionMultiplexer must not skip graph projection invalidation subscriber wiring");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_Api_role_registers_graph_projection_cache_invalidation_subscriber_when_auto_provider_promotes_to_distributed()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:Enabled"] = "true",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:CacheProvider"] = "Auto",
                    ["HotPathCache:Enabled"] = "true",
                    ["HotPathCache:Provider"] = "Redis",
                    ["HotPathCache:RedisConnectionString"] = "localhost:6379",
                    ["HotPathCache:ExpectedApiReplicaCount"] = "2",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = "false",
                    ["LlmCompletionCache:Enabled"] = "false",
                })
            .Build();
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(GraphProjectionCacheInvalidationSubscriberHostedService));

        registered.Should().BeTrue(
            "Auto projection cache on multi-replica hosts must wire Redis invalidation pub/sub like explicit Distributed backend");
    }

    [Fact]
    public void
        AddArchLucidApplicationServices_uses_distributed_graph_projection_cache_when_backend_distributed_even_if_cache_provider_memory()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = "Api",
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:Backend"] = "Distributed",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:CacheProvider"] = "Memory",
                    ["ArchLucid:KnowledgeGraph:ProjectionCache:RedisConnectionString"] = "localhost:6379",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = "false",
                    ["LlmCompletionCache:Enabled"] = "false",
                    ["HotPathCache:Enabled"] = "false",
                })
            .Build();
        ServiceCollection services = [];
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddSingleton(Mock.Of<IConnectionMultiplexer>());

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        IGraphSnapshotProjectionCache cache = provider.GetRequiredService<IGraphSnapshotProjectionCache>();

        cache.Should().BeOfType<GraphSnapshotProjectionDistributedCache>(
            "explicit ProjectionCache:Backend=Distributed must not fall back to in-process memory when CacheProvider=Memory");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_llm_cost_rate_override_warmup_for_sql_storage()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(LlmCostEstimationUsdRateOverrideWarmupHostedService));

        registered.Should().BeTrue(
            "Api replicas need the process-local LlmCostEstimationUsdRateOverrideCache warmed for request-time cost estimation");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_llm_wallet_settlement_hosted_service()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(LlmWalletSettlementHostedService));

        registered.Should().BeTrue(
            "each Api replica drains its own in-memory LlmWalletSettlementQueue after LLM wallet mutations enqueue locally");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_evidence_added_incremental_rereview_hosted_service()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(EvidenceAddedIncrementalReReviewHostedService));

        registered.Should().BeTrue(
            "bulk evidence upload enqueues incremental re-review work on the same Api replica that accepted the upload");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_operational_error_capture_drain_hosted_service()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(OperationalErrorCaptureDrainHostedService));

        registered.Should().BeTrue(
            "each Api replica drains its own in-memory operational error capture queue into SQL");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_sql_connection_pool_warmup_for_sql_storage()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(SqlConnectionPoolWarmupHostedService));

        registered.Should().BeTrue(
            "each Api replica warms its own SQL connection pool independently at startup");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_audit_retry_drain_hosted_service()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(AuditRetryDrainHostedService));

        registered.Should().BeTrue(
            "each Api replica drains its own InMemoryAuditRetryQueue after audit persistence retries enqueue locally");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_finding_engine_registration_distinctness_hosted_service()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(FindingEngineRegistrationDistinctnessHostedService));

        registered.Should().BeTrue(
            "every replica fail-fast validates finding-engine DI distinctness at startup");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_retrieval_embedding_drift_startup_validator()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(RetrievalEmbeddingDriftStartupValidator));

        registered.Should().BeTrue(
            "every replica fail-fast validates configured embedding model against vector index metadata at startup");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_configuration_validation_startup_probe()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(ConfigurationValidationHostedService));

        registered.Should().BeTrue(
            "configuration validation startup probe runs on every hosting role before accepting traffic");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_oidc_authority_startup_probe()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(OidcAuthorityStartupProbeHostedService));

        registered.Should().BeTrue(
            "OIDC authority reachability probe runs on every replica before accepting traffic");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_saml_signing_certificate_startup_warning()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(SamlSigningCertificateStartupWarningHostedService));

        registered.Should().BeTrue(
            "SAML signing certificate expiry warning runs on every replica at startup");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_leader_elected_outbox_operational_metrics()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(OutboxOperationalMetricsHostedService));

        registered.Should().BeTrue(
            "OutboxOperationalMetricsHostedService registers on Api but scrapes SQL only under HostLeaderElectionCoordinator");
    }

    [Fact]
    public void CosmosGraphSnapshotOutboxHostedService_is_not_registered_for_Api_role_even_when_GraphSnapshotsEnabled()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: true);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IHostedService) &&
            d.ImplementationType == typeof(CosmosGraphSnapshotOutboxHostedService));

        registered.Should().BeFalse(
            "CosmosGraphSnapshotOutboxHostedService is a worker-role hosted service and must not run on Api-only nodes");
    }

    [Fact]
    public async Task AddArchLucidApplicationServices_value_report_async_job_poll_works_across_separate_api_replica_roots()
    {
        static IValueReportJobQueue BuildReplicaQueue()
        {
            IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
            ServiceCollection services = [];
            services.AddSingleton(typeof(IConfiguration), configuration);
            services.AddLogging();

            Mock<IValueReportMetricsReader> metrics = new();
            metrics
                .Setup(m => m.ReadAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValueReportRawMetrics([], 1, 1, 0, 0, 0, 0, null, null, null, null, 0, null, null, null));

            services.AddSingleton(metrics.Object);
            services.AddSingleton(Mock.Of<IValueReportRenderer>());
            services.AddSingleton(Mock.Of<IAuditService>());

            _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

            ServiceProvider provider = services.BuildServiceProvider();

            return provider.GetRequiredService<IValueReportJobQueue>();
        }

        Guid tenantId = Guid.NewGuid();
        ValueReportJobRequest request = new(
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddDays(-30),
            DateTimeOffset.UtcNow);

        IValueReportJobQueue enqueueReplica = BuildReplicaQueue();
        IValueReportJobQueue pollReplica = BuildReplicaQueue();

        Guid jobId = enqueueReplica.Enqueue(request);

        ValueReportJobPollResult? observed = null;

        for (int attempt = 0; attempt < 40; attempt++)
        {
            ValueReportJobPollResult poll = pollReplica.TryPoll(jobId, ProjectScopeKey.Create(request.TenantId, request.WorkspaceId, request.ProjectId));

            if (poll.Found)
            {
                observed = poll;
                break;
            }

            await Task.Delay(25);
        }

        observed.Should().NotBeNull(
            "async value report jobs must be pollable from another Api replica via shared IDistributedCache state");
        observed!.Found.Should().BeTrue();
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_configuration_validation_startup_probe_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(ConfigurationValidationHostedService));

        count.Should().Be(1,
            "configuration validation must not register duplicate IHostedService descriptors per replica");
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_product_line_accessor_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d => d.ServiceType == typeof(IProductLineRequestAccessor));

        count.Should().Be(1,
            "product-line accessor must not register duplicate singleton descriptors");
    }

    [Fact]
    public void AddArchLucidApplicationServices_preserves_pre_registered_IProductLineRequestAccessor()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];
        Mock<IProductLineRequestAccessor> injectedAccessor = new();
        services.AddSingleton(injectedAccessor.Object);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = false,
            ValidateScopes = false
        });

        provider.GetRequiredService<IProductLineRequestAccessor>().Should().BeSameAs(injectedAccessor.Object,
            "composition must not replace a test or host-supplied product-line accessor registered before AddArchLucidApplicationServices");
    }

    [Fact]
    public void AddArchLucidApplicationServices_preserves_pre_registered_IProductCapabilityControllerCatalog()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];
        Mock<IProductCapabilityControllerCatalog> injectedCatalog = new();
        services.AddSingleton(injectedCatalog.Object);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = false,
            ValidateScopes = false
        });

        provider.GetRequiredService<IProductCapabilityControllerCatalog>().Should().BeSameAs(injectedCatalog.Object,
            "composition must not replace a test or host-supplied capability catalog registered before AddArchLucidApplicationServices");
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_startup_migration_health_state_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d => d.ServiceType == typeof(StartupMigrationHealthState));

        count.Should().Be(1,
            "startup migration health state must not register duplicate singleton descriptors per replica");
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_integration_event_publisher_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d => d.ServiceType == typeof(IIntegrationEventPublisher));

        count.Should().Be(1,
            "integration event publishing must not register duplicate IIntegrationEventPublisher factory descriptors on the shipped composition path");
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_oidc_authority_startup_probe_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(OidcAuthorityStartupProbeHostedService));

        count.Should().Be(1,
            "OIDC authority startup probe must not register duplicate IHostedService descriptors per replica");
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_saml_signing_certificate_startup_warning_once()
    {
        IConfiguration configuration = CreateSqlCompositionTestConfiguration(
            ArchLucidHostingRole.Api,
            graphSnapshotsEnabled: false);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        int count = services.Count(static d =>
            d.ServiceType == typeof(IHostedService)
            && d.ImplementationType == typeof(SamlSigningCertificateStartupWarningHostedService));

        count.Should().Be(1,
            "SAML signing certificate startup warning must not register duplicate IHostedService descriptors per replica");
    }

    [Fact]
    public void AddArchLucidApplicationServices_leaves_default_product_line_accessor_when_only_capability_catalog_is_pre_registered()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];
        Mock<IProductCapabilityControllerCatalog> injectedCatalog = new();
        services.AddSingleton(injectedCatalog.Object);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        IProductCapabilityControllerCatalog catalogInstance = injectedCatalog.Object;

        services.Count(static d => d.ServiceType == typeof(IProductCapabilityControllerCatalog)).Should().Be(1);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IProductCapabilityControllerCatalog)
            && ReferenceEquals(d.ImplementationInstance, catalogInstance),
            "pre-registered capability catalog must be preserved");

        services.Count(static d => d.ServiceType == typeof(IProductLineRequestAccessor)).Should().Be(1);
        services.Should().ContainSingle(static d =>
            d.ServiceType == typeof(IProductLineRequestAccessor)
            && d.ImplementationType == typeof(ProductLineRequestAccessor),
            "partial test-host overrides register the capability catalog independently from the default product-line accessor");
    }

    [Fact]
    public void AddArchLucidApplicationServices_leaves_default_capability_catalog_when_only_product_line_accessor_is_pre_registered()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];
        Mock<IProductLineRequestAccessor> injectedAccessor = new();
        services.AddSingleton(injectedAccessor.Object);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = false,
            ValidateScopes = false
        });

        provider.GetRequiredService<IProductLineRequestAccessor>().Should().BeSameAs(injectedAccessor.Object);

        services.Count(static d => d.ServiceType == typeof(IProductCapabilityControllerCatalog)).Should().Be(1);
        services.Should().ContainSingle(static d =>
            d.ServiceType == typeof(IProductCapabilityControllerCatalog)
            && d.ImplementationType == typeof(ProductCapabilityControllerCatalog),
            "partial test-host overrides register the accessor independently from the default capability catalog");
    }

    [Fact]
    public void AddArchLucidApplicationServices_preserves_pre_registered_TimeProvider()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];
        TimeProvider injectedClock = new FixedTimeProvider(new DateTimeOffset(2026, 10, 30, 12, 0, 0, TimeSpan.Zero));
        services.AddSingleton(injectedClock);

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = false,
            ValidateScopes = false
        });

        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(injectedClock,
            "composition must not replace a host- or test-supplied TimeProvider with TimeProvider.System");
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public void AddArchLucidApplicationServices_Api_role_registers_retrieval_indexing_processor_without_outbox_hosted_service()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Api);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);

        services.Any(static d => d.ServiceType == typeof(IRetrievalIndexingOutboxProcessor))
            .Should()
            .BeTrue("Api replicas enqueue retrieval indexing work and must resolve the outbox processor");

        services.Any(static d =>
                d.ServiceType == typeof(IHostedService)
                && d.ImplementationType == typeof(RetrievalIndexingOutboxHostedService))
            .Should()
            .BeFalse(
                "retrieval indexing outbox polling is worker/combined infrastructure, not Api role");
    }

    [Fact]
    public void AddArchLucidApplicationServices_Worker_role_registers_retrieval_indexing_outbox_hosted_service()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Worker);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Worker);

        services.Any(static d =>
                d.ServiceType == typeof(IHostedService)
                && d.ImplementationType == typeof(RetrievalIndexingOutboxHostedService))
            .Should()
            .BeTrue();
    }

    [Fact]
    public void AddArchLucidApplicationServices_registers_outbound_webhook_dry_run_probe()
    {
        IConfiguration configuration = CreateCompositionTestConfiguration(ArchLucidHostingRole.Combined);
        ServiceCollection services = [];

        _ = services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Combined);

        bool registered = services.Any(static d =>
            d.ServiceType == typeof(IOutboundWebhookDryRunService));

        registered.Should().BeTrue(
            "Host.Composition must register the outbound webhook dry-run probe consumed by WebhookSubscriptionTestService");
    }

    private static IConfiguration CreateSqlCompositionTestConfiguration(
        ArchLucidHostingRole role,
        bool graphSnapshotsEnabled)
    {
        string roleString = role switch
        {
            ArchLucidHostingRole.Api => "Api",
            ArchLucidHostingRole.Worker => "Worker",
            _ => "Combined"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = roleString,
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "Sql",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1",
                    ["CosmosDb:GraphSnapshotsEnabled"] = graphSnapshotsEnabled ? "true" : "false"
                })
            .Build();
    }

    private static IConfiguration CreateCompositionTestConfiguration(ArchLucidHostingRole role)
    {
        string roleString = role switch
        {
            ArchLucidHostingRole.Api => "Api",
            ArchLucidHostingRole.Worker => "Worker",
            _ => "Combined"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Hosting:Role"] = roleString,
                    ["ConnectionStrings:ArchLucid"] =
                        "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["ArchLucid:StorageProvider"] = "InMemory",
                    ["AgentExecution:Mode"] = "Simulator",
                    ["AzureOpenAI:Endpoint"] = "",
                    ["AzureOpenAI:ApiKey"] = "",
                    ["AzureOpenAI:DeploymentName"] = "",
                    ["AzureOpenAI:EmbeddingDeploymentName"] = "",
                    ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
                    ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
                    ["RateLimiting:Expensive:PermitLimit"] = "100000",
                    ["RateLimiting:Expensive:WindowMinutes"] = "1"
                })
            .Build();
    }
}
