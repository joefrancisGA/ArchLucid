using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>
/// Prevents incomplete discovery or partial class coverage from being read as global or environment-wide completeness.
/// </summary>
public static class OperationalDependencyCoverageCompletenessHonesty
{
    public sealed record Assessment(bool MayInferGlobalCompleteness, bool MayInferServiceEnvironmentCompleteness,
        IReadOnlyList<string> LimitationCodes);

    public static Assessment Classify(OperationalDependencyCoverageAssessment assessment, bool targetsTruncated,
        bool partialDiscovery = false, bool permissionGap = false, bool unsupportedResources = false)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        List<string> limitations = ["global-dependency-completeness-not-supported"];
        if (partialDiscovery)
            limitations.Add("incomplete-discovery-reported-gaps");
        if (permissionGap)
            limitations.Add("incomplete-discovery-reported-permissions");
        if (unsupportedResources)
            limitations.Add("incomplete-discovery-unsupported-resource-types");
        if (targetsTruncated)
            limitations.Add("service-candidate-list-truncated");
        if (assessment.RelationshipsTruncated)
            limitations.Add("relationship-list-truncated");

        foreach (OperationalDependencyClassCoverage coverage in assessment.Classes)
        {
            if (coverage.Status is "unknown" or "conflicting" or "partial")
                limitations.Add($"dependency-class-not-complete:{coverage.DependencyClass}");
            else if (coverage.Status == "no-dependency-observed" && !coverage.CanAssertScopedAbsence)
                limitations.Add($"scoped-absence-not-established:{coverage.DependencyClass}");
        }

        if (assessment.Relationships.Any(edge => edge.Status == "verified")
            && assessment.Classes.Any(c => c.Status is "unknown" or "partial" or "conflicting"))
        {
            limitations.Add("verified-relationships-do-not-imply-class-completeness");
        }

        bool serviceEnvironment = limitations.Count == 1
            && assessment.Classes.Count > 0
            && assessment.Classes.All(c => c.Status switch
            {
                "no-dependency-observed" => c.CanAssertScopedAbsence,
                "observed-within-scope" => true,
                _ => false,
            });
        return new Assessment(false, serviceEnvironment, limitations);
    }

    internal static Assessment Classify(OperationalDependencyCoverageAssessment assessment, bool targetsTruncated,
        OperationalDependencyDiscovery? discovery) =>
        Classify(assessment, targetsTruncated, discovery?.PartialCollection == true, discovery?.PermissionGap == true,
            discovery?.UnsupportedResources == true);
}