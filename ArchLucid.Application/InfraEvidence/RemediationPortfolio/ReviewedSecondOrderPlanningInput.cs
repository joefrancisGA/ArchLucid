using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

public sealed record ReviewedSecondOrderPlanningInput(
    DateTimeOffset ExpiresAt,
    RemediationPortfolioSecondOrderReview Review);

/// <summary>Read-only reviewed second-order planning inputs from an independently signed source.</summary>
public interface IReviewedSecondOrderPlanningSource
{
    Task<ReviewedSecondOrderPlanningInput?> ReadAsync(ProjectScopeKey scope, CancellationToken cancellationToken);
}

public sealed class RemediationSecondOrderWorkbenchAdvisory(IReviewedSecondOrderPlanningSource? source, TimeProvider clock)
{
    public async Task<RemediationSecondOrderPlanningAdvisory?> ReadAsync(ProjectScopeKey scope, CancellationToken cancellationToken)
    {
        if (source is null)
        {
            return null;
        }

        ReviewedSecondOrderPlanningInput? reviewed = await source.ReadAsync(scope, cancellationToken);
        if (reviewed is null || reviewed.Review.Scope.Project != scope || reviewed.ExpiresAt <= clock.GetUtcNow())
        {
            return RemediationSecondOrderPlanningAdvisory.NotReviewed();
        }

        SecondOrderRemediationSafetyGate.Review gate = SecondOrderRemediationSafetyGate.Evaluate(
            reviewed.Review.Scope,
            reviewed.Review.Baseline,
            reviewed.Review.Proposed,
            reviewed.Review.Policy,
            reviewed.Review.Contingencies);

        return RemediationSecondOrderPlanningAdvisory.FromGate(gate.Decision, gate.Reasons);
    }
}