using ArchLucid.Core.Audit;

namespace ArchLucid.Core.Governance.ComplianceDrift;

public static class ComplianceDriftFindingsTrendAuditTypes
{
    public static readonly IReadOnlyList<string> Opened = Array.AsReadOnly<string>(
    [
        AuditEventTypes.FindingsSnapshotSealed,
    ]);

    public static readonly IReadOnlyList<string> Resolved = Array.AsReadOnly<string>(
    [
        AuditEventTypes.FindingReviewApproved,
        AuditEventTypes.FindingReviewRejected,
        AuditEventTypes.FindingReviewOverridden,
    ]);
}
