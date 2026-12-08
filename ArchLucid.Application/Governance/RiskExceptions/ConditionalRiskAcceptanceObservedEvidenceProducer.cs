using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

namespace ArchLucid.Application.Governance;

/// <summary>Assembles FND-138 observed evidence from basis, inventory graph, and scoped audit control evaluations.</summary>
public sealed class ConditionalRiskAcceptanceObservedEvidenceProducer(
    IAuditControlEvaluationRepository? auditControlEvaluationRepository = null,
    IFindingInspectReadRepository? findingInspectReadRepository = null)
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
        if (auditControlEvaluationRepository is null
            || inventoryGraph is null
            || string.IsNullOrWhiteSpace(basis.CompensatingControlId))
        {
            return [];
        }

        if (!Guid.TryParse(basis.CompensatingControlId.Trim(), out Guid controlId))
            return [];

        Guid snapshotId = inventoryGraph.Snapshot.SnapshotId;

        if (snapshotId == Guid.Empty)
            return [];

        AuditControlEvaluationRecord? evaluation = await auditControlEvaluationRepository.TryGetLatestByControlInScopeAsync(
            scope,
            controlId,
            snapshotId,
            cancellationToken);

        return ConditionalRiskAcceptanceControlObservationMapper.FromEvaluation(evaluation);
    }
}