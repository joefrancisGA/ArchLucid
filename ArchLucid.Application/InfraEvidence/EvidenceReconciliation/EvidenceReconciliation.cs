using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.InfraEvidence.EvidenceReconciliation;

public static class EvidenceReconciliation
{
    public enum Mode { Unknown, Current, Historical }
    public enum Outcome { NotTestable, Inconclusive, TimeDependent, Resolved, Refuted }
    public enum Reason
    {
        InvalidRequest, MissingEvidence, ConflictingVersions, VerifiedConfigurationChange,
        PropagationPending, PermissionDenied, RetryBudgetExhausted, AuthorityUnresolved, AuthoritySelected,
        MissingStorageControls, StorageControlConflict, StorageRestriction, StorageConfigurationAllows,
        UnsupportedEndpoint,
    }

    public sealed record VersionedAssertion(ScopedEvidenceAssertions.Assertion Assertion, string? Version);

    public sealed record VerifiedChange(ResourceAnalysisCoverage.Binding Binding, Guid ResourceId,
        EvidenceAuthority.Claim Claim, string Before, string After, DateTimeOffset ChangedAt,
        string EvidenceReference, bool Verified);

    public sealed record Request(EvidenceAuthority.Query Authority, Mode Mode, string? ExpectedValue = null,
        VerifiedChange? Change = null);

    public sealed record VersionStamp(string EvidenceReference, string? Version, DateTimeOffset ObservedAt,
        DateTimeOffset AppliesFrom, DateTimeOffset AppliesUntil);

    public sealed record Result(Outcome Outcome, Reason Reason, DateTimeOffset AsOf,
        string? SupportedValue, ScopedEvidenceAssertions.Report Original,
        IReadOnlyList<ScopedEvidenceAssertions.Report> FollowUp, IReadOnlyList<string> Dependencies,
        int ProbeAttempts = 0, EvidenceAuthority.Reason? AuthorityReason = null)
    {
        public IReadOnlyList<VersionStamp> Versions { get; init; } = [];
        public VerifiedChange? RecordedChange { get; init; }
    }
}
