using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public interface IConditionalRiskAcceptanceObservedEvidenceProducer
{
    Task<ConditionalRiskAcceptanceObservedEvidenceDto?> TryAssembleAsync(
        ProjectScopeKey scope,
        OperationalDependencyGraph? inventoryGraph,
        RiskExceptionConditionalApprovalBasis basis,
        CancellationToken cancellationToken = default);
}