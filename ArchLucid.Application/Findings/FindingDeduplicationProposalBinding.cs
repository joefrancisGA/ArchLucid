namespace ArchLucid.Application.Findings;

/// <summary>HTTP-safe proposal binding without pulling Decisioning types into Api models.</summary>
public sealed record FindingDeduplicationProposalBinding(
    Guid LeftSnapshotId,
    string LeftFindingId,
    IReadOnlyList<string> LeftCitations,
    Guid RightSnapshotId,
    string RightFindingId,
    IReadOnlyList<string> RightCitations);