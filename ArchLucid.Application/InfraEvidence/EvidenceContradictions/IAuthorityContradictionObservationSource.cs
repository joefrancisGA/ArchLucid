namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>
/// Server-owned adapter for independently attributable observations already collected and authenticated for the exact run pin.
/// This port must not create receipts from capture-only coverage notes, declarations or public request input.
/// </summary>
public interface IAuthorityContradictionObservationSource
{
    Task<IReadOnlyList<EvidenceContradictionRetentionWorkItem>> ReadAsync(
        EvidenceContradictionReporter.EvidencePin expected, CancellationToken cancellationToken);
}
