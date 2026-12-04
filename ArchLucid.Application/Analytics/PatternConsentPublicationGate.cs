namespace ArchLucid.Application.Analytics;

internal sealed record ApprovedPatternContribution(Guid TenantId, Guid ConsentVersion);
internal sealed record PatternTenantConsent(Guid TenantId, Guid Version, bool Permitted);

/// <summary>
/// Evaluates one staged pattern cohort against its authorized current consent snapshot.
/// The returned count is absent below the existing publication floor. Do not use stored
/// aggregates or cached historical authorization as substitutes for the two inputs.
/// </summary>
internal static class PatternConsentPublicationGate
{
    internal static int? Evaluate(
        IEnumerable<ApprovedPatternContribution> stagedContributions,
        IEnumerable<PatternTenantConsent> currentConsent)
    {
        var allowed = currentConsent
            .Where(row => row.TenantId != Guid.Empty)
            .GroupBy(row => row.TenantId)
            .Select(group => group.Distinct().Take(2).ToArray())
            .Where(rows => rows.Length == 1 && rows[0].Permitted && rows[0].Version != Guid.Empty)
            .ToDictionary(rows => rows[0].TenantId, rows => rows[0].Version);
        int distinct = stagedContributions
            .Where(row => allowed.TryGetValue(row.TenantId, out var consent) && row.ConsentVersion == consent)
            .Select(row => row.TenantId)
            .Distinct()
            .Count();
        return distinct >= PatternInsightsService.DefaultMinimumContributingTenants ? distinct : null;
    }
}
