using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

public interface IEvidenceContradictionFindingsRetentionApplier
{
    Task ApplyQueuedRetentionAsync(FindingsSnapshot snapshot, FindingAnalysisContext? analysisContext, CancellationToken cancellationToken);
}