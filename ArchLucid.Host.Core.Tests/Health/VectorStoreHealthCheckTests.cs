using ArchLucid.Core.Retrieval;
using ArchLucid.Host.Core.Health;
using ArchLucid.Retrieval.Indexing;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Moq;

namespace ArchLucid.Host.Core.Tests.Health;

[Trait("Category", "Unit")]
public sealed class VectorStoreHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_is_healthy_when_vector_index_is_in_memory()
    {
        IConfiguration configuration = BuildConfiguration(
            new Dictionary<string, string?> { ["Retrieval:VectorIndex"] = "InMemory" });

        VectorStoreHealthCheck check = new(configuration, new ServiceCollection().BuildServiceProvider());

        HealthCheckResult result =
            await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Description.Should().Contain("InMemory");
    }

    [Fact]
    public async Task CheckHealthAsync_is_degraded_when_azure_search_client_is_not_configured()
    {
        IConfiguration configuration = BuildConfiguration(
            new Dictionary<string, string?> { ["Retrieval:VectorIndex"] = "AzureSearch" });

        VectorStoreHealthCheck check = new(configuration, new ServiceCollection().BuildServiceProvider());

        HealthCheckResult result =
            await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Degraded);
        result.Description.Should().Contain("not configured");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CheckHealthAsync_preserves_probe_cancellation_but_reports_provider_failure(bool callerCanceled)
    {
        IConfiguration configuration = BuildConfiguration(
            new Dictionary<string, string?> { ["Retrieval:VectorIndex"] = "AzureSearch" });
        using CancellationTokenSource caller = new();
        Mock<IRetrievalQueryService> search = new();
        search.Setup(s => s.SearchAsync(It.IsAny<RetrievalQuery>(), caller.Token))
            .Returns(() =>
            {
                if (callerCanceled)
                {
                    caller.Cancel();
                    return Task.FromCanceled<IReadOnlyList<RetrievalHit>>(caller.Token);
                }

                return Task.FromException<IReadOnlyList<RetrievalHit>>(new OperationCanceledException(caller.Token));
            });

        using ServiceProvider services = new ServiceCollection()
            .AddSingleton(Mock.Of<IAzureSearchClient>())
            .AddSingleton(search.Object)
            .BuildServiceProvider();
        VectorStoreHealthCheck check = new(configuration, services);

        if (callerCanceled)
        {
            OperationCanceledException canceled = await Assert.ThrowsAsync<OperationCanceledException>(
                () => check.CheckHealthAsync(new HealthCheckContext(), caller.Token));
            canceled.CancellationToken.Should().Be(caller.Token);
        }
        else
        {
            HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), caller.Token);
            result.Status.Should().Be(HealthStatus.Degraded);
        }

        search.Verify(s => s.SearchAsync(It.IsAny<RetrievalQuery>(), caller.Token), Times.Once);
    }

    private static IConfiguration BuildConfiguration(IReadOnlyDictionary<string, string?> values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
