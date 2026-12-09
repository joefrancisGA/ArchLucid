using ArchLucid.Application.InfraEvidence.OperationalImpact;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>Maps FND-149 second-order operational gate results into portfolio impact issues.</summary>
public static class RemediationPortfolioSecondOrderSafety
{
    public static IReadOnlyList<PortfolioIssue> Evaluate(RemediationPortfolioSecondOrderReview review)
    {
        if (review is null)
        {
            throw new ArgumentNullException(nameof(review));
        }

        SecondOrderRemediationSafetyGate.Review gate = SecondOrderRemediationSafetyGate.Evaluate(
            review.Scope,
            review.Baseline,
            review.Proposed,
            review.Policy,
            review.Contingencies);

        List<PortfolioIssue> issues = new List<PortfolioIssue>();
        string subject = "second-order-operational";

        switch (gate.Decision)
        {
            case SecondOrderRemediationSafetyGate.Verdict.Blocked:
                issues.Add(new PortfolioIssue(subject, "second_order_operational_blocked"));
                break;
            case SecondOrderRemediationSafetyGate.Verdict.Hold:
                issues.Add(new PortfolioIssue(subject, "second_order_operational_hold"));
                break;
            case SecondOrderRemediationSafetyGate.Verdict.Unknown:
                issues.Add(new PortfolioIssue(subject, "second_order_operational_unknown"));
                break;
            case SecondOrderRemediationSafetyGate.Verdict.Eligible:
                break;
            default:
                issues.Add(new PortfolioIssue(subject, "second_order_operational_unrecognized_verdict"));
                break;
        }

        return issues.AsReadOnly();
    }

    public static bool BlocksModeledPortfolio(RemediationPortfolioSecondOrderReview review)
    {
        SecondOrderRemediationSafetyGate.Review gate = SecondOrderRemediationSafetyGate.Evaluate(
            review.Scope,
            review.Baseline,
            review.Proposed,
            review.Policy,
            review.Contingencies);

        return gate.Decision == SecondOrderRemediationSafetyGate.Verdict.Blocked;
    }
}