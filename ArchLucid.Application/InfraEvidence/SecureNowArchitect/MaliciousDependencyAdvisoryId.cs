namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class MaliciousDependencyAdvisoryId
{
    internal static string Normalize(string? advisoryId)
    {
        if (string.IsNullOrWhiteSpace(advisoryId))
            return string.Empty;

        return advisoryId.Trim().ToUpperInvariant();
    }

    internal static IReadOnlyList<string> ExpandAliases(string advisoryId, IReadOnlyList<string>? aliases)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        string canonical = Normalize(advisoryId);
        if (canonical.Length > 0)
            set.Add(canonical);

        if (aliases is not null)
        {
            foreach (string alias in aliases)
            {
                string normalized = Normalize(alias);
                if (normalized.Length > 0)
                    set.Add(normalized);
            }
        }

        return set.OrderBy(id => id, StringComparer.Ordinal).ToArray();
    }
}
