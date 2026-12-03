namespace ArchLucid.Contracts.Findings;

/// <summary>Run-local advisory notes for the same capture as the recorded resource coverage.</summary>
public sealed record RecordedResourceContradictions(Guid RunId, Guid ContextSnapshotId, Guid EvidenceArtifactId,
    IReadOnlyList<Finding> Notes);
