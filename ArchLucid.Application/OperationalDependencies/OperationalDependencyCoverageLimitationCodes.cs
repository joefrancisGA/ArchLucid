namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Stable limitation codes emitted by coverage honesty classification and report rendering.</summary>
internal static class OperationalDependencyCoverageLimitationCodes
{
    public const string GlobalDependencyCompletenessNotSupported = "global-dependency-completeness-not-supported";
    public const string IncompleteDiscoveryReportedGaps = "incomplete-discovery-reported-gaps";
    public const string IncompleteDiscoveryReportedPermissions = "incomplete-discovery-reported-permissions";
    public const string IncompleteDiscoveryUnsupportedResourceTypes = "incomplete-discovery-unsupported-resource-types";
    public const string ServiceCandidateListTruncated = "service-candidate-list-truncated";
    public const string RelationshipListTruncated = "relationship-list-truncated";
    public const string VerifiedRelationshipsDoNotImplyClassCompleteness =
        "verified-relationships-do-not-imply-class-completeness";
}
