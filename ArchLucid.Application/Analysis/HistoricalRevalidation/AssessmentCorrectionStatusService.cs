using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Scoped read model for assessment supersession history and display state (FND-110).</summary>
public sealed class AssessmentCorrectionStatusService(
    AssessmentCorrectionSupersessionRecorder recorder,
    IScopeContextProvider scopes)
{
    public async Task<AssessmentCorrectionStatusProjection.View> GetStatusAsync(
        Guid originalAssessmentId,
        string originalDescriptorSha256,
        bool coverageComplete,
        CancellationToken cancellationToken)
    {
        ScopeContext scope = scopes.GetCurrentScope();
        ProjectScopeKey key = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        IReadOnlyList<ArchLucid.Core.Analysis.HistoricalRevalidation.AssessmentCorrectionSupersession> history =
            await recorder.ReadHistoryAsync(key, originalAssessmentId, cancellationToken);

        return AssessmentCorrectionStatusProjection.Project(
            originalAssessmentId,
            originalDescriptorSha256,
            history,
            coverageComplete);
    }
}