using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceObservedAuditControlContextResolver
{
    internal static async Task<ConditionalRiskAcceptanceObservedAuditControlContext?> TryResolveAsync(
        ProjectScopeKey scope,
        RiskExceptionConditionalApprovalBasis basis,
        IAuditAssessmentRepository? auditAssessmentRepository,
        IAuditEvidenceSnapshotRepository? auditEvidenceSnapshotRepository,
        IAuditFrameworkRepository? auditFrameworkRepository,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(basis);

        if (string.IsNullOrWhiteSpace(basis.CompensatingControlId))
            return null;

        if (auditAssessmentRepository is null || auditEvidenceSnapshotRepository is null)
            return null;

        IReadOnlyList<AuditAssessmentRecord> activeAssessments =
            await auditAssessmentRepository.ListActiveByScopeAsync(scope, cancellationToken);

        if (activeAssessments.Count == 0)
            return null;

        foreach (AuditAssessmentRecord assessment in activeAssessments.OrderByDescending(static row => row.CreatedUtc))
        {
            Guid? controlId = await ConditionalRiskAcceptanceCompensatingControlCatalogResolver.TryResolveControlIdAsync(
                auditFrameworkRepository,
                scope.TenantId,
                assessment.FrameworkId,
                basis.CompensatingControlId,
                cancellationToken);

            if (controlId is null || controlId == Guid.Empty)
                continue;

            IReadOnlyList<AuditEvidenceSnapshotHeaderRecord> snapshots =
                await auditEvidenceSnapshotRepository.ListByAssessmentInScopeAsync(scope, assessment.AssessmentId, cancellationToken);

            AuditEvidenceSnapshotHeaderRecord? latestSnapshot = snapshots
                .OrderByDescending(static header => header.CreatedUtc)
                .FirstOrDefault();

            if (latestSnapshot is null)
                continue;

            return new ConditionalRiskAcceptanceObservedAuditControlContext(
                controlId.Value,
                assessment.FrameworkId,
                latestSnapshot.AuditEvidenceSnapshotId);
        }

        return null;
    }
}