namespace ArchLucid.Application.OperationalDependencies;

/// <summary>
/// Wire values for <see cref="Contracts.InfraEvidence.OperationalDependencyCoverageEdge.Status"/>.
/// Distinct from <see cref="OperationalDependencyClassCoverageStatuses"/>.
/// </summary>
internal static class OperationalDependencyCoverageEdgeStatuses
{
    public const string Unknown = "unknown";
    public const string Verified = "verified";
    public const string Inferred = "inferred";
    public const string Stale = "stale";
}
