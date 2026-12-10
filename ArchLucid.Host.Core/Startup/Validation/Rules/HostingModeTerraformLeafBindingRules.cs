using ArchLucid.Core.Hosting;

namespace ArchLucid.Host.Core.Startup.Validation.Rules;

internal static class HostingModeTerraformLeafBindingRules
{
    public static void Collect(IConfiguration configuration, List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(errors);

        string normalizedHostingMode = ResolveNormalizedHostingMode(configuration);

        errors.AddRange(HostingModeTerraformLeafHostBindingValidator.CollectHostBindingErrors(
            configuration,
            normalizedHostingMode));
    }

    internal static string ResolveNormalizedHostingMode(IConfiguration configuration)
    {
        string? rawHosting = configuration["SecureNow:Hosting"];

        if (SecureNowHostingModes.TryNormalize(rawHosting, out string normalized))
        {
            return normalized;
        }

        return SecureNowHostingModes.ArchLucidHosted;
    }
}