using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Immutable record of a read-only temporal reconciliation attempt. Does not mutate sealed snapshot bytes.</summary>
public sealed record TemporalSnapshotReconciliationReceipt(
    ProjectSnapshotScopeKey Scope,
    string Source,
    string BeforeBand,
    string BeforeReason,
    string RecollectionDisposition,
    int RecollectionAttempts,
    string? FinalAssessmentOutcome,
    DateTimeOffset RecordedUtc);