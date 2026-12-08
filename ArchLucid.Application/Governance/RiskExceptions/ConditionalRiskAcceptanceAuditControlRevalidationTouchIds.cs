using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceAuditControlRevalidationTouchIds
{
    internal static async Task<IReadOnlyList<string>> CollectAsync(
        IAuditFrameworkRepository? auditFrameworkRepository,
        Guid tenantId,
        Guid frameworkId,
        Guid controlId,
        CancellationToken cancellationToken)
    {
        List<string> touchIds =
        [
            controlId.ToString("D"),
        ];

        if (auditFrameworkRepository is null)
            return touchIds;

        IReadOnlyList<AuditControlRecord> controls =
            await auditFrameworkRepository.ListControlsAsync(tenantId, frameworkId, cancellationToken);

        AuditControlRecord? match = controls.FirstOrDefault(control => control.ControlId == controlId);

        if (match is not null && !string.IsNullOrWhiteSpace(match.ControlNumber))
            touchIds.Add(match.ControlNumber.Trim());

        return touchIds
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static value => value, StringComparer.Ordinal)
            .ToArray();
    }
}