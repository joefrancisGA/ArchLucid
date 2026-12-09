using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceCompensatingControlCatalogResolver
{
    internal static async Task<Guid?> TryResolveControlIdAsync(
        IAuditFrameworkRepository? auditFrameworkRepository,
        Guid tenantId,
        Guid frameworkId,
        string compensatingControlId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(compensatingControlId))
            return null;

        string trimmed = compensatingControlId.Trim();

        if (Guid.TryParse(trimmed, out Guid parsed))
            return parsed;

        if (auditFrameworkRepository is null || frameworkId == Guid.Empty)
            return null;

        IReadOnlyList<AuditControlRecord> controls =
            await auditFrameworkRepository.ListControlsAsync(tenantId, frameworkId, cancellationToken);

        AuditControlRecord? match = controls.FirstOrDefault(control =>
            string.Equals(control.ControlNumber, trimmed, StringComparison.OrdinalIgnoreCase));

        return match?.ControlId;
    }
}