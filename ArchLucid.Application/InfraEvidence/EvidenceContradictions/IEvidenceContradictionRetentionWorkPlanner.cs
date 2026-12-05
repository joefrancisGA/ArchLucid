using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

public interface IEvidenceContradictionRetentionWorkPlanner
{
    Task TryEnqueueForAuthorityRunAsync(RunRecord run, FindingAnalysisContext? analysisContext, CancellationToken cancellationToken);
}
