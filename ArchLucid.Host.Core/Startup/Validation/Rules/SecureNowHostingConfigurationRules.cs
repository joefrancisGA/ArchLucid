using ArchLucid.Core.Hosting;

namespace ArchLucid.Host.Core.Startup.Validation.Rules;

internal static class SecureNowHostingConfigurationRules
{
    public static void Collect(IConfiguration configuration, List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(errors);

        string? rawHosting = configuration["SecureNow:Hosting"];

        if (string.IsNullOrWhiteSpace(rawHosting))
        {
            return;
        }

        if (SecureNowHostingModes.TryNormalize(rawHosting, out _))
        {
            return;
        }

        errors.Add(
            "SecureNow:Hosting must be a recognized hosting mode when set "
            + "(e.g., 'ArchLucidHosted' / 'InTenant'; see ADR 0104) "
            + $"(got '{rawHosting.Trim()}').");
    }
}