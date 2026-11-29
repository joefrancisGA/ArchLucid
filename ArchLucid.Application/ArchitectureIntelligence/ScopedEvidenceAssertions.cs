using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.ArchitectureIntelligence;

/// <summary>Typed assertions supplied by an authorized, deterministic evidence adapter.</summary>
public static class ScopedEvidenceAssertions
{
    public enum ValueKind { Unknown, Boolean, NetworkAccess, Duration }
    public enum Status { InvalidBatch, Incomplete, Incomparable, NoConflictObserved, Conflict }
    public enum Qualification { Comparable, Unverified, UnknownValue, UnsupportedProperty, InvalidInterval, AmbiguousReceipt }

    public sealed record RawValue(ValueKind Kind, string? Text, string? Unit = null);

    /// <summary>The adapter binds each original source alias to the canonical CloudResourceId before comparison.</summary>
    public sealed record Assertion(ResourceAnalysisCoverage.Binding Binding, Guid CloudResourceId,
        string? OriginalResourceId, EvidenceAuthority.Claim Claim, string Source, AnalyticalCapability.EvidenceSchema Schema,
        ProvenanceKind Provenance, string EvidenceReference, IReadOnlyList<string> Lineage,
        RawValue Value, bool ProvenanceVerified, bool CollectionPermissionVerified,
        AnalyticalCapability.EvidenceStatus Completeness, DateTimeOffset ObservedAt,
        DateTimeOffset ApplicableFrom, DateTimeOffset ApplicableUntil);

    public sealed record Observation(Assertion Original, Qualification Qualification, EvidenceAuthority.EvidenceReceipt? Canonical);

    /// <summary>Equivalent observations share a value and interval but retain independent original receipts.</summary>
    public sealed record EvidenceGroup(IReadOnlyList<Observation> Observations);

    public sealed record Conflict(EvidenceGroup First, EvidenceGroup Second,
        DateTimeOffset OverlapFrom, DateTimeOffset OverlapUntil, IReadOnlyList<string> Dependencies);

    public sealed record Report(Status Status, IReadOnlyList<Observation> Observations, IReadOnlyList<Conflict> Conflicts);
}
