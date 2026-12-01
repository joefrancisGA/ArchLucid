using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Persistence.Cosmos;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentExecutionTraceRepositoryRegistrationTests
{
    [Theory]
    [InlineData("InMemory", true, typeof(CosmosAgentExecutionTraceRepository), ServiceLifetime.Singleton)]
    [InlineData("Sql", true, typeof(CosmosAgentExecutionTraceRepository), ServiceLifetime.Scoped)]
    [InlineData("InMemory", false, typeof(InMemoryAgentExecutionTraceRepository), ServiceLifetime.Singleton)]
    [InlineData("Sql", false, typeof(AgentExecutionTraceRepository), ServiceLifetime.Scoped)]
    public void Host_registers_the_configured_trace_repository_once(
        string storageProvider,
        bool cosmosEnabled,
        Type expectedImplementation,
        ServiceLifetime expectedLifetime)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ArchLucid:StorageProvider"] = storageProvider,
            ["ConnectionStrings:ArchLucid"] =
                "Server=localhost;Database=ArchLucidCompositionTests;Integrated Security=true;TrustServerCertificate=True",
            ["AgentExecution:Mode"] = "Simulator",
            ["CosmosDb:AgentTracesEnabled"] = cosmosEnabled ? "true" : "false",
        }).Build();
        ServiceCollection services = new();
        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Combined);

        ServiceDescriptor[] traceRepositories = services
            .Where(descriptor => descriptor.ServiceType == typeof(IAgentExecutionTraceRepository))
            .ToArray();
        // The last descriptor is what an ordinary single-service resolution selects.
        Assert.NotEmpty(traceRepositories);
        Assert.Equal(expectedImplementation, traceRepositories[^1].ImplementationType);
        Assert.Equal(expectedLifetime, traceRepositories[^1].Lifetime);
        Assert.Single(traceRepositories);
    }
}
