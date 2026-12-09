using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>Optional FND-149 second-order operational inputs reviewed alongside portfolio impact modeling.</summary>
public sealed record RemediationPortfolioSecondOrderReview(
    ProjectSnapshotScopeKey Scope,
    OperationalScenario Baseline,
    OperationalScenario Proposed,
    OperationalSafetyPolicy Policy,
    IReadOnlyList<OperationalDependencyContingency> Contingencies);