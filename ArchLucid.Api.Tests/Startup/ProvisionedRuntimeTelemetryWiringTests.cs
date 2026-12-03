using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests.Startup;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class ProvisionedMaliciousDependencyWiringTests(OpenApiContractWebAppFactory factory)
    : IClassFixture<OpenApiContractWebAppFactory>
{
    [Fact]
    public async Task Api_resolves_one_of_each_dependency_service_with_the_provisioned_catalog()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;

        Assert.IsType<ProvisionedMaliciousDependencyCatalogSource>(
            Assert.Single(services.GetServices<IVerifiedMaliciousDependencyCatalogSource>()));
        Assert.IsType<MaliciousDependencyAuthorizedEvidenceService>(
            Assert.Single(services.GetServices<IMaliciousDependencyAuthorizedEvidenceService>()));
        Assert.IsType<MaliciousDependencyPreInstallGateService>(
            Assert.Single(services.GetServices<IMaliciousDependencyPreInstallGateService>()));
    }
}
