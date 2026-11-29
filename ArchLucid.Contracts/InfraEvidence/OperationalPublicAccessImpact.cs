namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Conditional impact of one proposed configuration change. Not an observed outage, approval, or change request.</summary>
public sealed record OperationalPublicAccessImpact(
    string Status, string TargetId, string TargetLabel, string RecordedPublicAccess, OperationalDependencyCoverageCitation? BaselineEvidence,
    bool TopologyComplete, int? MinimumModeledCriticalClientOutages, int? MaximumModeledCriticalClientOutages,
    IReadOnlyList<string> Limitations, IReadOnlyList<OperationalPublicAccessClientImpact> Clients);

public sealed record OperationalPublicAccessClientImpact(
    string ClientId, string ClientLabel, string PathClassification, string ModeledAvailabilityBefore, string ModeledAvailabilityAfter,
    IReadOnlyList<OperationalDependencyCoverageCitation> Evidence);
