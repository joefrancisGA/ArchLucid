using ArchLucid.Core.Analysis;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;

public interface ICoverageEngineeringRepository
{
    Task ObserveAsync(ProjectScopeKey scope, CoverageEngineeringSignal signal, CancellationToken ct);
    Task<CoverageEngineeringMetrics> GetMetricsAsync(ProjectScopeKey scope, CancellationToken ct);
    Task<IReadOnlyList<CoverageEngineeringCase>> ListCasesAsync(ProjectScopeKey scope, CancellationToken ct);
    Task<IReadOnlyList<CoverageEngineeringImpact>> ListImpactsAsync(ProjectScopeKey scope, Guid caseId, CancellationToken ct);
    Task<Guid?> FindOpenContradictionCaseIdAsync(ProjectScopeKey scope, string subjectKey, string product,
        Guid assessmentId, Guid evidenceArtifactId, CancellationToken ct);
    Task<bool> ReviewAsync(ProjectScopeKey scope, Guid caseId, string reviewerId, CoverageEngineeringReview review,
        DateTime recordedUtc, CancellationToken ct);
}
