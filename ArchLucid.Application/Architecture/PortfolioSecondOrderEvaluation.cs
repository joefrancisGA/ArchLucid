using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

internal sealed record PortfolioSecondOrderEvaluation(
    IReadOnlyList<string> AdvisoryGaps,
    OperationalDependencyConcentrationGraphPreviewResponse? ConcentrationGraphPreview,
    OperationalDependencyGraph? DependencyGraph,
    PortfolioConcentrationEvaluationContext? ConcentrationContext);