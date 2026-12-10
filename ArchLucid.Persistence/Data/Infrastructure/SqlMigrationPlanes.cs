namespace ArchLucid.Persistence.Data.Infrastructure;

/// <summary>Classifies embedded DbUp script resource names into system vs tenant planes.</summary>
internal static class SqlMigrationPlanes
{
    private const string BaselineToken = ".Migrations.Baseline.";

    public static bool IsSystemPlaneScript(string embeddedResourceName)
    {
        return !string.IsNullOrWhiteSpace(embeddedResourceName) && embeddedResourceName.Contains(".Migrations.System.", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSecureNowPlaneScript(string embeddedResourceName)
    {
        return !string.IsNullOrWhiteSpace(embeddedResourceName)
               && embeddedResourceName.Contains(".Migrations.SecureNow.", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsTenantPlaneScript(string embeddedResourceName)
    {
        if (string.IsNullOrWhiteSpace(embeddedResourceName))
            return false;

        if (!embeddedResourceName.Contains(".Migrations.", StringComparison.OrdinalIgnoreCase))
            return false;

        if (embeddedResourceName.Contains(BaselineToken, StringComparison.OrdinalIgnoreCase))
            return false;

        if (IsSystemPlaneScript(embeddedResourceName))
            return false;

        if (IsSecureNowPlaneScript(embeddedResourceName))
            return false;

        return true;
    }
}