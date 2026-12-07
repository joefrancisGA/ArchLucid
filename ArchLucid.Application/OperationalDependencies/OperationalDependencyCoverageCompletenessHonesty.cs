using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>
/// Prevents incomplete discovery or partial class coverage from being read as global or environment-wide completeness.
/// </summary>
public static class OperationalDependencyCoverageCompletenessHonesty
{
    /// <param name="MayInferGlobalCompleteness">
    /// Always <c>false</c>. Global completeness is never inferred from a scoped coverage assessment;
    /// this is a guaranteed capability denial (paired with
    /// <see cref="OperationalDependencyCoverageLimitationCodes.GlobalDependencyCompletenessNotSupported"/>),
    /// not a computed outcome that varies by input.
    /// </param>
    public sealed record Assessment(bool MayInferGlobalCompleteness, bool MayInferServiceEnvironmentCompleteness,
        IReadOnlyList<string> LimitationCodes);

    public static Assessment Classify(OperationalDependencyCoverageAssessment assessment, bool targetsTruncated,
        bool partialDiscovery = false, bool permissionGap = false, bool unsupportedResources = false)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        List<string> limitations = [OperationalDependencyCoverageLimitationCodes.GlobalDependencyCompletenessNotSupported];
        if (partialDiscovery)
            limitations.Add(OperationalDependencyCoverageLimitationCodes.IncompleteDiscoveryReportedGaps);
        if (permissionGap)
            limitations.Add(OperationalDependencyCoverageLimitationCodes.IncompleteDiscoveryReportedPermissions);
        if (unsupportedResources)
            limitations.Add(OperationalDependencyCoverageLimitationCodes.IncompleteDiscoveryUnsupportedResourceTypes);
        if (targetsTruncated)
            limitations.Add(OperationalDependencyCoverageLimitationCodes.ServiceCandidateListTruncated);
        if (assessment.RelationshipsTruncated)
            limitations.Add(OperationalDependencyCoverageLimitationCodes.RelationshipListTruncated);

        // Prefix limitation codes stay in fixed order above; emit class-related codes by DependencyClass.
        foreach (OperationalDependencyClassCoverage coverage in assessment.Classes
            .OrderBy(static coverage => coverage.DependencyClass, StringComparer.Ordinal))
        {
            if (coverage.Status is OperationalDependencyClassCoverageStatuses.Unknown
                or OperationalDependencyClassCoverageStatuses.Conflicting
                or OperationalDependencyClassCoverageStatuses.Partial)
            {
                limitations.Add($"dependency-class-not-complete:{coverage.DependencyClass}");
            }
            else if (coverage.Status == OperationalDependencyClassCoverageStatuses.NoDependencyObserved
                && !coverage.CanAssertScopedAbsence)
            {
                limitations.Add($"scoped-absence-not-established:{coverage.DependencyClass}");
            }
        }

        if (assessment.Relationships.Any(edge => edge.Status == OperationalDependencyCoverageEdgeStatuses.Verified)
            && assessment.Classes.Any(c => c.Status is OperationalDependencyClassCoverageStatuses.Unknown
                or OperationalDependencyClassCoverageStatuses.Partial
                or OperationalDependencyClassCoverageStatuses.Conflicting))
        {
            limitations.Add(OperationalDependencyCoverageLimitationCodes.VerifiedRelationshipsDoNotImplyClassCompleteness);
        }

        bool serviceEnvironment = limitations.Count == 1
            && assessment.Classes.Count > 0
            && assessment.Classes.All(c => c.Status switch
            {
                OperationalDependencyClassCoverageStatuses.NoDependencyObserved => c.CanAssertScopedAbsence,
                OperationalDependencyClassCoverageStatuses.ObservedWithinScope => true,
                _ => false,
            });
        // Invariant: MayInferGlobalCompleteness is always false for this classifier.
        return new Assessment(MayInferGlobalCompleteness: false, serviceEnvironment, limitations);
    }

    internal static Assessment Classify(OperationalDependencyCoverageAssessment assessment, bool targetsTruncated,
        OperationalDependencyDiscovery? discovery) =>
        Classify(assessment, targetsTruncated, discovery?.PartialCollection == true, discovery?.PermissionGap == true,
            discovery?.UnsupportedResources == true);
}
