using ArchLucid.Application.Common;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PlatformCapabilityActorRegistrationTests
{
    [Theory]
    [InlineData(ArchLucidHostingRole.Api, false)]
    [InlineData(ArchLucidHostingRole.Api, true)]
    [InlineData(ArchLucidHostingRole.Worker, true)]
    public void Actor_context_is_scoped_and_registered_once_with_or_without_authority(
        ArchLucidHostingRole role,
        bool includeAuthority)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ArchLucid:StorageProvider"] = "InMemory",
                ["AgentExecution:Mode"] = "Simulator"
            })
            .Build();
        ServiceCollection services = [];
        services.AddHttpContextAccessor();
        services.AddPlatformCapability(configuration, role);

        if (includeAuthority)
            services.AddAuthorityCapability(configuration, role);

        ServiceDescriptor descriptor = Assert.Single(services, service => service.ServiceType == typeof(IActorContext));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(HttpActorContext), descriptor.ImplementationType);
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using IServiceScope scope = provider.CreateScope();
        Assert.IsType<HttpActorContext>(scope.ServiceProvider.GetRequiredService<IActorContext>());
    }
}
