using ArchLucid.Contracts.Advisory.Workflow;

namespace ArchLucid.Decisioning.Alerts;

/// <summary>
///     Defense-in-depth scoping for recommendation rows passed into alert evaluation.
/// </summary>
internal static class AlertEvaluationRecordScope
{
    internal static IEnumerable<RecommendationRecord> ForRun(AlertEvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.RunId is null)
            return [];

        Guid runId = context.RunId.Value;

        return context.RecommendationRecords.Where(record =>
            record.RunId == runId
            && record.TenantId == context.TenantId
            && record.WorkspaceId == context.WorkspaceId
            && record.ProjectId == context.ProjectId);
    }
}