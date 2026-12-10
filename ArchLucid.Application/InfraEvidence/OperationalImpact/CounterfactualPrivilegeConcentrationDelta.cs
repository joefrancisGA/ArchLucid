namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>FND-147 bounded privilege-concentration delta between two modeled grant rosters.</summary>
public static class CounterfactualPrivilegeConcentrationDelta
{
    public sealed record PrivilegedGrant(string PrincipalId, string ResourceScope);

    public sealed record Review(
        int BaselineConcentratedPrincipalCount,
        int ProposedConcentratedPrincipalCount,
        IReadOnlyList<string> IntroducedConcentratedPrincipals,
        IReadOnlyList<string> RemovedConcentratedPrincipals);

    public static Review Compare(IReadOnlyList<PrivilegedGrant> baseline, IReadOnlyList<PrivilegedGrant> proposed)
    {
        if (baseline is null)
        {
            throw new ArgumentNullException(nameof(baseline));
        }

        if (proposed is null)
        {
            throw new ArgumentNullException(nameof(proposed));
        }

        IReadOnlySet<string> baselineConcentrated = ConcentratedPrincipals(baseline);
        IReadOnlySet<string> proposedConcentrated = ConcentratedPrincipals(proposed);

        List<string> introduced = proposedConcentrated.Except(baselineConcentrated, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        List<string> removed = baselineConcentrated.Except(proposedConcentrated, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        return new Review(
            baselineConcentrated.Count,
            proposedConcentrated.Count,
            introduced.AsReadOnly(),
            removed.AsReadOnly());
    }

    private static HashSet<string> ConcentratedPrincipals(IReadOnlyList<PrivilegedGrant> grants)
    {
        Dictionary<string, HashSet<string>> scopesByPrincipal = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (PrivilegedGrant grant in grants)
        {
            if (grant is null || string.IsNullOrWhiteSpace(grant.PrincipalId) || string.IsNullOrWhiteSpace(grant.ResourceScope))
            {
                throw new ArgumentException("Invalid privileged grant.", nameof(grants));
            }

            if (!scopesByPrincipal.TryGetValue(grant.PrincipalId, out HashSet<string>? scopes))
            {
                scopes = new HashSet<string>(StringComparer.Ordinal);
                scopesByPrincipal[grant.PrincipalId] = scopes;
            }

            scopes.Add(grant.ResourceScope);
        }

        HashSet<string> concentrated = new HashSet<string>(StringComparer.Ordinal);

        foreach (KeyValuePair<string, HashSet<string>> row in scopesByPrincipal)
        {
            if (row.Value.Count >= 2)
            {
                concentrated.Add(row.Key);
            }
        }

        return concentrated;
    }
}