using ArchLucid.Core.Configuration;

namespace ArchLucid.Host.Core.Startup.Validation.Rules;

internal static class SqlTopologySecureNowCutoverRules
{
    public static void Collect(IConfiguration configuration, List<string> errors)
    {
        SqlTopologyOptions? topology =
            configuration.GetSection(SqlTopologyOptions.SectionPath).Get<SqlTopologyOptions>();

        if (topology is null || !topology.SecureNowPerTenantCatalogCutoverEnabled)
            return;

        if (topology.Mode != SqlTopologyMode.SystemWithPerTenantCatalogs)
        {
            errors.Add(
                "ArchLucid:SqlTopology:SecureNowPerTenantCatalogCutoverEnabled requires SqlTopology:Mode=SystemWithPerTenantCatalogs.");

            return;
        }

        if (string.IsNullOrWhiteSpace(topology.SecureNowCatalogConnectionStringTemplate))
            errors.Add(
                "ArchLucid:SqlTopology:SecureNowCatalogConnectionStringTemplate is required when SecureNowPerTenantCatalogCutoverEnabled is true.");

        if (!string.IsNullOrWhiteSpace(topology.DevelopmentSecureNowConnectionString))
            errors.Add(
                "ArchLucid:SqlTopology:DevelopmentSecureNowConnectionString is for dev-only single-catalog exercise; do not combine with SecureNowPerTenantCatalogCutoverEnabled.");
    }
}