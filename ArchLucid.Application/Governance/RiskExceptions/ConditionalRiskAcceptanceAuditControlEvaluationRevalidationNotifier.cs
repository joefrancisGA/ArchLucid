using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

/// <summary>Notifies FND-137 after scoped audit control evaluation is durably recorded.</summary>
public sealed class ConditionalRiskAcceptanceAuditControlEvaluationRevalidationNotifier(
    IConditionalRiskAcceptanceRevalidationControlListener? controlListener = null,
    IAuditFrameworkRepository? auditFrameworkRepository = null)
{
    public async Task NotifyAfterPersistedEvaluationAsync(
        ScopeContext scope,
        Guid frameworkId,
        Guid controlId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (controlListener is null)
            return;

        IReadOnlyList<string> touchIds = await ConditionalRiskAcceptanceAuditControlRevalidationTouchIds.CollectAsync(
            auditFrameworkRepository,
            scope.TenantId,
            frameworkId,
            controlId,
            cancellationToken);

        if (touchIds.Count == 0)
            return;

        await controlListener.NotifyControlTouchesAsync(scope, touchIds, cancellationToken);
    }
}