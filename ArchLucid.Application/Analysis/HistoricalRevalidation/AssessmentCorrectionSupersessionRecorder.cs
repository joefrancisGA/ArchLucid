using System.Text.Json;

using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Transactional append of supersession metadata plus durable operator audit (FND-110).</summary>
public sealed class AssessmentCorrectionSupersessionRecorder(
    IAssessmentCorrectionSupersessionStore store,
    IScopeContextProvider scopes,
    IAuditService audit,
    TimeProvider time)
{
    public async Task<AssessmentCorrectionSupersessionAppendOutcome> RecordAsync(
        ProjectScopeKey scope,
        AssessmentCorrectionSupersession row,
        IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        EnsureActive(scope);
        AssessmentCorrectionSupersessionAppendOutcome outcome =
            await store.AppendAsync(scope, row, transaction, cancellationToken);

        if (outcome is AssessmentCorrectionSupersessionAppendOutcome.Created)
        {
            await audit.LogAsync(new AuditEvent
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                EventType = AuditEventTypes.AssessmentCorrectionSupersessionRecorded,
                OccurredUtc = time.GetUtcNow().UtcDateTime,
                ActorUserId = row.ActorPrincipalId,
                ActorUserName = row.ActorPrincipalId,
                ExplicitActor = true,
                CorrelationId = row.SupersessionId.ToString("D"),
                DataJson = JsonSerializer.Serialize(new
                {
                    row.SupersessionId,
                    row.OriginalAssessmentId,
                    row.CorrectedAssessmentId,
                    row.InvestigationState,
                    row.CampaignId,
                    row.SupersessionApprovalId,
                }),
            }, transaction, cancellationToken);
        }

        return outcome;
    }

    public Task<IReadOnlyList<AssessmentCorrectionSupersession>> ReadHistoryAsync(
        ProjectScopeKey scope,
        Guid originalAssessmentId,
        CancellationToken cancellationToken) =>
        store.ReadForOriginalAssessmentAsync(scope, originalAssessmentId, cancellationToken);

    private void EnsureActive(ProjectScopeKey scope)
    {
        ScopeContext current = scopes.GetCurrentScope();

        if (current.TenantId != scope.TenantId || current.WorkspaceId != scope.WorkspaceId || current.ProjectId != scope.ProjectId)
            throw new UnauthorizedAccessException("Assessment supersession recording is limited to the active project scope.");
    }
}