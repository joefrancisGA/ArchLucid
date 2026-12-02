using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using SecureNow.CompileFacades;

namespace SecureNow.Api.CompileFailures;

internal static class AuthorityRegistration
{
    internal static IServiceCollection Register(IServiceCollection services, IConfiguration configuration) =>
        services.AddPlatformCapability(configuration).AddAuthorityCapability(configuration);
}
