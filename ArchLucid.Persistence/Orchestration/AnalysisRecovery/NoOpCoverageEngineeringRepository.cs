using ArchLucid.Core.Analysis;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>Non-SQL demo hosts do not create durable engineering cases or send notifications.</summary>
public sealed class NoOpCoverageEngineeringRepository : ICoverageEngineeringRepository
{
    public Task ObserveAsync(ProjectScopeKey scope, CoverageEngineeringSignal signal, CancellationToken ct) => Task.CompletedTask;

    public Task<CoverageEngineeringMetrics> GetMetricsAsync(ProjectScopeKey scope, CancellationToken ct) =>
        Task.FromResult(new CoverageEngineeringMetrics(0, 0, 0, 0));

    public Task<IReadOnlyList<CoverageEngineeringCase>> ListCasesAsync(ProjectScopeKey scope, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CoverageEngineeringCase>>([]);

    public Task<IReadOnlyList<CoverageEngineeringImpact>> ListImpactsAsync(ProjectScopeKey scope, Guid caseId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CoverageEngineeringImpact>>([]);

    public Task<Guid?> FindOpenContradictionCaseIdAsync(ProjectScopeKey scope, string subjectKey, string product,
        Guid assessmentId, Guid evidenceArtifactId, CancellationToken ct) => Task.FromResult<Guid?>(null);

    public Task<bool> ReviewAsync(ProjectScopeKey scope, Guid caseId, string reviewerId, CoverageEngineeringReview review,
        DateTime recordedUtc, CancellationToken ct) => Task.FromResult(false);
}
