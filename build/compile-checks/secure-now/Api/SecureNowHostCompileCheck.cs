using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using SecureNow.CompileFacades;

namespace SecureNow.Api;

internal static class SecureNowHostCompileCheck
{
    // Deliberately no Program, builder, service-provider build, route mapping, or startup.
    internal static IServiceCollection Compose(IServiceCollection services, IConfiguration configuration) =>
        services.AddPlatformCapability(configuration)
            .AddInfraEvidenceCapability(configuration)
            .AddGovernanceCapability(configuration);
}
