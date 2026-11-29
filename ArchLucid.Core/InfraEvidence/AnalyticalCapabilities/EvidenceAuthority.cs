using ArchLucid.Contracts.Common;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Versioned property authority over evidence already verified by scoped callers.</summary>
public static class EvidenceAuthority
{
    public enum AssertionState { Unknown, Desired, Observed, Effective }
    public enum EvidencePlane { Unknown, ControlPlane, DataPlane }

    public enum Reason
    {
        InvalidQuery,
        PolicyRevisionMismatch,
        CapabilityUnverified,
        NoApplicableRule,
        NoEligibleEvidence,
        AmbiguousEvidence,
        EqualPrecedenceDisagreement,
        Resolved,
    }

    public sealed record Claim(CloudProvider Provider, string ResourceType, string Property,
        AssertionState State, EvidencePlane Plane);

    /// <summary>Lower precedence number is stronger. Windows are inclusive at start and exclusive at end.</summary>
    public sealed record SourceRule(Claim Claim, string Source, AnalyticalCapability.EvidenceSchema Schema,
        ProvenanceKind RequiredProvenance, int Precedence, DateTimeOffset StartsAt, DateTimeOffset? EndsAt, TimeSpan MaxAge);

    public sealed record ScopedCapabilityEvidence(ResourceAnalysisCoverage.Binding Binding, Guid CloudResourceId,
        AnalyticalCapability.Observations Observations);

    public sealed record Query(int PolicyRevision, ResourceAnalysisCoverage.Binding AuthorizedBinding,
        Guid CloudResourceId, Claim Claim, DateTimeOffset AsOf,
        AnalyticalCapability.Query Capability, ScopedCapabilityEvidence? CapabilityEvidence);

    /// <summary>
    /// Receipt from an authorized deterministic adapter. Value is an already-normalized claim value, not raw cloud
    /// data. The adapter independently establishes integrity, permission, completeness and the applicability interval.
    /// </summary>
    public sealed record EvidenceReceipt(ResourceAnalysisCoverage.Binding Binding, Guid CloudResourceId, Claim Claim,
        string Source, AnalyticalCapability.EvidenceSchema Schema, ProvenanceKind Provenance,
        string EvidenceReference, string Value, bool ProvenanceVerified, bool CollectionPermissionVerified,
        AnalyticalCapability.EvidenceStatus Completeness, DateTimeOffset ObservedAt,
        DateTimeOffset ApplicableFrom, DateTimeOffset ApplicableUntil);

    /// <summary>Unresolved results carry a reason only and never return candidate values or references.</summary>
    public sealed record Assessment(int PolicyRevision, Reason Reason, string? Value,
        IReadOnlyList<string> EvidenceReferences)
    {
        public bool IsResolved => Reason == EvidenceAuthority.Reason.Resolved;
    }
}
