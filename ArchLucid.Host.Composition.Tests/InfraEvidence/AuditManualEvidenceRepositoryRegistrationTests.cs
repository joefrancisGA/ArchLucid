using ArchLucid.Host.Composition.Configuration;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.InfraEvidence;

/// <summary>
///     GitHub #5386: storage composition must wire only the explicit Sql / NoOp adapters.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuditManualEvidenceRepositoryRegistrationTests
{
    [Theory]
    [InlineData("InMemory", typeof(NoOpAuditManualEvidenceRepository))]
    [InlineData("Sql", typeof(SqlAuditManualEvidenceRepository))]
    public void AddArchLucidStorage_registers_explicit_audit_manual_evidence_adapter(
        string storageProvider,
        Type expectedImplementation)
    {
        IConfiguration configuration = BuildConfiguration(storageProvider);
        ServiceCollection services = [];
        services.AddSingleton(typeof(IConfiguration), configuration);
        services.AddLogging();
        _ = services.AddArchLucidStorage(configuration);

        ServiceDescriptor? registration = services
            .LastOrDefault(descriptor => descriptor.ServiceType == typeof(IAuditManualEvidenceRepository));

        registration.Should().NotBeNull();
        registration!.ImplementationType.Should().Be(expectedImplementation);
    }

    private static IConfiguration BuildConfiguration(string storageProvider)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ArchLucid:StorageProvider"] = storageProvider,
                    ["ConnectionStrings:ArchLucid"] = storageProvider == "InMemory"
                        ? InMemoryStartupSqlConnectionStringSentinel.Value
                        : "Server=.;Database=ArchLucidTests;Trusted_Connection=True;TrustServerCertificate=True",
                    ["HotPathCache:Enabled"] = "false",
                    ["LlmCompletionCache:Enabled"] = "false",
                })
            .Build();
    }
}
