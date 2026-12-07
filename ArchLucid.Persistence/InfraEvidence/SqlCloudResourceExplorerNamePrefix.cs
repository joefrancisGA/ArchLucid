using ArchLucid.Persistence.Sql;

namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>
///     Operator <c>namePrefix</c> for <c>GET /infra-evidence/cloud-resources</c>.
///     The SQL list concatenates this token into <c>LIKE</c>, so wildcards must be literals.
/// </summary>
internal static class SqlCloudResourceExplorerNamePrefix
{
    internal static string? Normalize(string? namePrefix)
    {
        if (string.IsNullOrWhiteSpace(namePrefix))
            return null;

        return SqlLikePattern.Escape(namePrefix.Trim());
    }
}
