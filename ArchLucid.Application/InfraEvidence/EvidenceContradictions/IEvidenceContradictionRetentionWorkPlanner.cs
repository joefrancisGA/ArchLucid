using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

public interface IEvidenceContradictionRetentionWorkPlanner
{
    void TryEnqueueForAuthorityRun(RunRecord run, FindingAnalysisContext? analysisContext);
}