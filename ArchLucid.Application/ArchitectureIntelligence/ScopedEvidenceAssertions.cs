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

    /// <summary>Trusted adapter identity for the original measurement, not the collection channel or citation ID.</summary>
    public sealed record MeasurementOrigin(string Producer, string ObservationKey);

    /// <summary>The adapter binds each original source alias to the canonical CloudResourceId before comparison.</summary>
    public sealed record Assertion(ResourceAnalysisCoverage.Binding Binding, Guid CloudResourceId,
        string? OriginalResourceId, EvidenceAuthority.Claim Claim, string Source, AnalyticalCapability.EvidenceSchema Schema,
        ProvenanceKind Provenance, string EvidenceReference, IReadOnlyList<string> Lineage,
        RawValue Value, bool ProvenanceVerified, bool CollectionPermissionVerified,
        AnalyticalCapability.EvidenceStatus Completeness, DateTimeOffset ObservedAt,
        DateTimeOffset ApplicableFrom, DateTimeOffset ApplicableUntil)
    {
        public MeasurementOrigin? Origin { get; init; }
    }

    public sealed record Observation(Assertion Original, Qualification Qualification, EvidenceAuthority.EvidenceReceipt? Canonical);

    /// <summary>Equivalent observations retain all original receipts. Receipt count does not imply independence.</summary>
    public sealed record EvidenceGroup(IReadOnlyList<Observation> Observations)
    {
        public int KnownMeasurementCount { get; init; }

        public bool IndependentlyCorroborated { get; init; }
    }

    public sealed record Conflict(EvidenceGroup First, EvidenceGroup Second,
        DateTimeOffset OverlapFrom, DateTimeOffset OverlapUntil, IReadOnlyList<string> Dependencies);

    public sealed record Report(Status Status, IReadOnlyList<Observation> Observations, IReadOnlyList<Conflict> Conflicts)
    {
        public IReadOnlyList<EvidenceGroup> ComparableGroups { get; init; } = [];
    }
}
