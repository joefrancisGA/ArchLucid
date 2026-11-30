extern alias CanonicalComposition;

using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using CanonicalRegistrars = CanonicalComposition::ArchLucid.Host.Composition.Startup.ServiceCollectionExtensions;

namespace SecureNow.CompileFacades;

/// <summary>
///     Projects only the three allowed HTTP-role registration signatures for the TB-2400 compile check.
///     The existing host owns all registrations, and this assembly is not a production composition root.
/// </summary>
public static class SecureNowCapabilityExtensions
{
    public static IServiceCollection AddPlatformCapability(
        this IServiceCollection services,
        IConfiguration configuration) =>
        CanonicalRegistrars.AddPlatformCapability(services, configuration, ArchLucidHostingRole.Api);

    public static IServiceCollection AddInfraEvidenceCapability(
        this IServiceCollection services,
        IConfiguration configuration) =>
        CanonicalRegistrars.AddInfraEvidenceCapability(services, configuration, ArchLucidHostingRole.Api);

    public static IServiceCollection AddGovernanceCapability(
        this IServiceCollection services,
        IConfiguration configuration) =>
        CanonicalRegistrars.AddGovernanceCapability(services, configuration, ArchLucidHostingRole.Api);
}
