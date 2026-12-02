using System.Net;
using System.Net.Http.Json;

using ArchLucid.AgentRuntime.Batch;
using ArchLucid.AgentRuntime;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Costing;
using ArchLucid.Host.Composition.Startup.Modules;
using ArchLucid.Host.Composition.Startup.Modules.Agents;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CostAndBatchClockRegistrationTests
{
    [Fact]
    public async Task Azure_retail_prices_refresh_after_the_host_clock_passes_the_cache_ttl()
    {
        ManualClock clock = new();
        int requests = 0;
        using DelegateHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                Items = new[]
                {
                    new
                    {
                        CurrencyCode = "USD",
                        Type = "Consumption",
                        UnitOfMeasure = "1 Hour",
                        UnitPrice = ++requests,
                        SkuName = "Standard_D2s_v3",
                        ServiceName = "Virtual Machines",
                        ArmRegionName = "eastus",
                    },
                },
            }),
        });
        using HttpClient http = new(handler, disposeHandler: false) { BaseAddress = new Uri("https://pricing.example.invalid/") };
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(http));
        CoordinatorArtifactsCompositionModule.Register(services, new ConfigurationBuilder().Build());
        using ServiceProvider provider = services.BuildServiceProvider();
        AzureRetailPricesCatalogClient client = provider.GetRequiredService<AzureRetailPricesCatalogClient>();

        Task<decimal?> LookupAsync() => client.TryGetConsumptionMonthlyUsdAsync(
            "Virtual Machines", "eastus", "Standard_D2s_v3", 1, CancellationToken.None);

        (await LookupAsync()).Should().Be(730m);
        clock.Advance(TimeSpan.FromHours(23));
        (await LookupAsync()).Should().Be(730m);
        requests.Should().Be(1);

        clock.Advance(TimeSpan.FromHours(2));
        (await LookupAsync()).Should().Be(1460m);
        requests.Should().Be(2);
    }

    [Theory]
    [InlineData("aws")]
    [InlineData("gcp")]
    public async Task Other_public_pricing_lookups_consult_the_host_clock(string cloud)
    {
        ManualClock clock = new();
        using DelegateHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using HttpClient http = new(handler, disposeHandler: false) { BaseAddress = new Uri("https://pricing.example.invalid/") };
        ServiceCollection services = new();
        services.AddLogging();
        services.AddOptions<GcpBillingCatalogOptions>().Configure(static options => options.ApiKey = "test-only");
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(http));
        CoordinatorArtifactsCompositionModule.Register(services, new ConfigurationBuilder().Build());
        using ServiceProvider provider = services.BuildServiceProvider();

        decimal? result = cloud == "aws"
            ? await provider.GetRequiredService<AwsPublicPricingClient>().TryGetEc2OnDemandMonthlyUsdAsync(
                "us-east-1", "m5.large", 1, CancellationToken.None)
            : await provider.GetRequiredService<GcpCloudBillingCatalogClient>().TryGetComputeEngineMonthlyUsdAsync(
                "n2-standard-2", 1, CancellationToken.None);

        result.Should().BeNull();
        clock.ReadCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Batch_completion_checks_its_deadline_against_the_host_clock()
    {
        ManualClock clock = new();
        int statusRequests = 0;
        using DelegateHandler handler = new(request =>
        {
            string body = request.RequestUri!.AbsolutePath switch
            {
                "/openai/files" => """{"id":"file-test"}""",
                "/openai/batches" => """{"id":"batch-test"}""",
                "/openai/batches/batch-test" => ++statusRequests == 1
                    ? """{"status":"in_progress"}"""
                    : """{"status":"failed"}""",
                _ => throw new InvalidOperationException("Unexpected fake batch request."),
            };
            if (statusRequests == 1)
                clock.Advance(TimeSpan.FromMinutes(2));

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        });
        using HttpClient http = new(handler, disposeHandler: false);
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{LlmBatchOptions.SectionPath}:Enabled"] = "true",
            [$"{LlmBatchOptions.SectionPath}:MaxWaitMinutes"] = "1",
            [$"{LlmBatchOptions.SectionPath}:PollIntervalSeconds"] = "5",
            ["AzureOpenAI:Endpoint"] = "https://batch.example.invalid",
            ["AzureOpenAI:DeploymentName"] = "test-deployment",
            ["AzureOpenAI:ApiKey"] = "test-only",
        }).Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(config);
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<ILlmCostEstimator, LlmCostEstimator>();
        services.AddSingleton<ILlmCostEstimationUsdRateOverride, NoOpLlmCostEstimationUsdRateOverride>();
        LlmBatchCompositionModule.Register(services, config);
        services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(http));
        using ServiceProvider provider = services.BuildServiceProvider();
        IBatchAgentCompletionClient batch = provider.GetRequiredService<IBatchAgentCompletionClient>();

        Func<Task> act = () => batch.RunChatCompletionsBatchAsync(
            [new BatchChatCompletionItem("item-1", "system", "user")], CancellationToken.None);

        await act.Should().ThrowAsync<TimeoutException>();
        statusRequests.Should().Be(1);
    }

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public int ReadCount { get; private set; }

        public override DateTimeOffset GetUtcNow()
        {
            ReadCount++;
            return _utcNow;
        }

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }

    private sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class FixedClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }
}
