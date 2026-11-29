namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>An operator read of a single authorized dependency graph. No selected target means inventory only.</summary>
public sealed record OperationalDependencyCoverageResponse(
    IReadOnlyList<OperationalDependencyCoverageTarget> Targets, bool TargetsTruncated, OperationalDependencyCoverageAssessment? Assessment)
{
    public OperationalPublicAccessImpact? PublicAccessSimulation { get; init; }
    public IReadOnlyList<OperationalPrivateDnsLinkOption>? PrivateDnsLinks { get; init; }
    public bool PrivateDnsLinksTruncated { get; init; }
    public OperationalPrivateDnsLinkImpact? PrivateDnsLinkSimulation { get; init; }
}

public sealed record OperationalDependencyCoverageTarget(string Id, string Label, string Kind);

public sealed record OperationalDependencyCoverageAssessment(
    int SchemaVersion, string ServiceId, string ServiceLabel, string Environment, DateTimeOffset FromUtc, DateTimeOffset ToUtc,
    IReadOnlyList<OperationalDependencyCoverageSource> Sources, IReadOnlyList<OperationalDependencyClassCoverage> Classes,
    IReadOnlyList<OperationalDependencyCoverageEdge> Relationships, bool RelationshipsTruncated, string DiagramMermaid, string ReportMarkdown);

public sealed record OperationalDependencyCoverageSource(string Source, Guid SnapshotId, string? Version, DateTimeOffset? RecordedUtc);

public sealed record OperationalDependencyCoverageCitation(
    Guid SnapshotId, string RecordId, string NativeRelationship, string? Provenance, string? SourceRule);

public sealed record OperationalDependencyClassCoverage(
    string DependencyClass, string Status, bool CanAssertScopedAbsence, IReadOnlyList<string> Reasons,
    string ReadOnlyVerification, IReadOnlyList<OperationalDependencyCoverageCitation> Checks);

public sealed record OperationalDependencyCoverageEdge(
    string DependentId, string DependentLabel, string DependencyId, string DependencyLabel, string DependencyClass,
    string Status, string Reason, OperationalDependencyCoverageCitation Evidence);
