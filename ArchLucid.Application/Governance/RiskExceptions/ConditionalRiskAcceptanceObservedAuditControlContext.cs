namespace ArchLucid.Application.Governance;

internal sealed record ConditionalRiskAcceptanceObservedAuditControlContext(
    Guid ControlId,
    Guid FrameworkId,
    Guid AuditEvidenceSnapshotId);