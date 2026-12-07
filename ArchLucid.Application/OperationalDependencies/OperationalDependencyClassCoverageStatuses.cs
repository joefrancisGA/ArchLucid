namespace ArchLucid.Application.OperationalDependencies;

/// <summary>
/// Wire values for <see cref="Contracts.InfraEvidence.OperationalDependencyClassCoverage.Status"/>.
/// Keep these centralized so classifier, evaluator, and report paths cannot drift by typo.
/// </summary>
internal static class OperationalDependencyClassCoverageStatuses
{
    public const string Unknown = "unknown";
    public const string Partial = "partial";
    public const string Conflicting = "conflicting";
    public const string ObservedWithinScope = "observed-within-scope";
    public const string NoDependencyObserved = "no-dependency-observed";
}
