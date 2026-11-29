using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceReconciliation;

/// <summary>
/// Optional authorized configuration-reader seam. Implementations read only the exact requested resource and property
/// through an existing scoped collector. Do not test anonymous reachability or make configuration changes.
/// </summary>
public interface IReadOnlyEvidenceReconciliationProbe
{
    Task<ProbeRead> ReadAsync(Request request, CancellationToken cancellationToken);
}

public enum ProbeStatus { Unavailable, RetryLater, PermissionDenied, Observed }

public sealed record ProbeRead(ProbeStatus Status, IReadOnlyList<VersionedAssertion> Assertions);
