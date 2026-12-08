using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

namespace ArchLucid.Application.Governance;

/// <summary>Assembles FND-138 observed evidence from basis, inventory graph, and scoped audit control evaluations.</summary>
public sealed class ConditionalRiskAcceptanceObservedEvidenceProducer(
    IAuditControlEvaluationRepository? auditControlEvaluationRepository = null,
    IFindingInspectReadRepository? findingInspectReadRepository = null,
    IAuditAssessmentRepository? auditAssessmentRepository = null,
    IAuditEvidenceSnapshotRepository? auditEvidenceSnapshotRepository = null,
    IAuditFrameworkRepository? auditFrameworkRepository = null)
    : IConditionalRiskAcceptanceObservedEvidenceProducer
{
    public async Task<ConditionalRiskAcceptanceObservedEvidenceDto?> TryAssembleAsync(
        ProjectScopeKey scope,
        OperationalDependencyGraph? inventoryGraph,
        RiskExceptionConditionalApprovalBasis basis,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(basis);

        ConditionalRiskAcceptanceConditionValidity.ObservedEvidence? baseline =
            ConditionalRiskAcceptanceObservedEvidenceAssembler.TryAssemble(inventoryGraph, basis);

        if (baseline is null)
            return null;

        IReadOnlyList<bool> controlObservations = await ResolveControlObservationsAsync(
            scope,
            inventoryGraph,
            basis,
            cancellationToken);

        int? liveRisk = await ConditionalRiskAcceptanceFindingLiveRiskResolver.TryResolveRiskScoreAsync(
            findingInspectReadRepository,
            scope,
            basis,
            cancellationToken);

        int risk = liveRisk ?? baseline.Risk;

        return new ConditionalRiskAcceptanceObservedEvidenceDto(
            baseline.Surface,
            risk,
            controlObservations,
            baseline.ControlValidUntilTick);
    }

    private async Task<IReadOnlyList<bool>> ResolveControlObservationsAsync(
        ProjectScopeKey scope,
        OperationalDependencyGraph? inventoryGraph,
        RiskExceptionConditionalApprovalBasis basis,
        CancellationToken cancellationToken)
    {
        if (auditControlEvaluationRepository is null || string.IsNullOrWhiteSpace(basis.CompensatingControlId))
            return [];

        ConditionalRiskAcceptanceObservedAuditControlContext? auditContext =
            await ConditionalRiskAcceptanceObservedAuditControlContextResolver.TryResolveAsync(
                scope,
                basis,
                auditAssessmentRepository,
                auditEvidenceSnapshotRepository,
                auditFrameworkRepository,
                cancellationToken);

        if (auditContext is null)
            return [];

        AuditControlEvaluationRecord? evaluation = await auditControlEvaluationRepository.TryGetLatestByControlInScopeAsync(
            scope,
            auditContext.ControlId,
            auditContext.AuditEvidenceSnapshotId,
            cancellationToken);

        return ConditionalRiskAcceptanceControlObservationMapper.FromEvaluation(evaluation);
    }
}