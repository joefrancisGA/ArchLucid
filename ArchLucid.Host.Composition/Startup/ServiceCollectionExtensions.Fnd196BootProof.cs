using ArchLucid.Host.Composition.Composition;
using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Host.Composition.Startup;

public static partial class ServiceCollectionExtensions
{
    /// <summary>
    ///     FND-196 boot proof only: platform, infra-evidence, and governance facades without authority.
    ///     Production hosts must continue to call <see cref="AddArchLucidApplicationServices" />.
    /// </summary>
    public static IServiceCollection AddArchLucidThreeCapabilityBootProofServices(
        this IServiceCollection services,
        IConfiguration configuration,
        ArchLucidHostingRole hostingRole)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        RegisterHostedStartupProbes(services, configuration);
        RegisterProductLineRequestAccessor(services, configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.AddPlatformCapability(configuration, hostingRole);
        services.AddInfraEvidenceCapability(configuration, hostingRole);
        services.AddGovernanceCapability(configuration, hostingRole);
        AuthorityOmissionBootProofAdapterRegistrar.RegisterWhenActive(services, configuration);

        return services;
    }
}