using ArchLucid.Contracts.Decisioning;

namespace ArchLucid.Application.Feasibility;

/// <summary>FND-173/174 slice 1: map capability and entitlement observations to prerequisite verdicts.</summary>
public static class RemediationPrerequisiteFeasibilityEvaluator
{
    public static RemediationFeasibilityVerdictDto Evaluate(
        IReadOnlyList<RemediationPrerequisitePredicate> predicates,
        IReadOnlyList<CustomerCapabilityObservation> capabilities,
        IReadOnlyList<CustomerEntitlementObservation> entitlements)
    {
        ArgumentNullException.ThrowIfNull(predicates);
        ArgumentNullException.ThrowIfNull(capabilities);
        ArgumentNullException.ThrowIfNull(entitlements);

        List<string> blocking = [];
        int satisfied = 0;

        foreach (RemediationPrerequisitePredicate predicate in predicates)
        {
            bool capabilityOk = capabilities.Any(row =>
                string.Equals(row.ServiceSku, predicate.PredicateId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(row.Support, predicate.RequiredSupport, StringComparison.Ordinal));

            bool entitlementOk = entitlements.Any(row =>
                string.Equals(row.Feature, predicate.PredicateId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(row.Support, predicate.RequiredSupport, StringComparison.Ordinal));

            if (capabilityOk || entitlementOk)
            {
                satisfied++;
                continue;
            }

            bool unknown = capabilities.Any(row =>
                    string.Equals(row.ServiceSku, predicate.PredicateId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(row.Support, CustomerEvidenceSupportKind.Unknown, StringComparison.Ordinal))
                || entitlements.Any(row =>
                    string.Equals(row.Feature, predicate.PredicateId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(row.Support, CustomerEvidenceSupportKind.Unknown, StringComparison.Ordinal));

            if (unknown)
            {
                blocking.Add($"unknown_predicate:{predicate.PredicateId}");
            }
            else
            {
                blocking.Add($"unsatisfied_predicate:{predicate.PredicateId}");
            }
        }

        if (predicates.Count == 0)
        {
            return new RemediationFeasibilityVerdictDto { Verdict = "inconclusive", BlockingReasons = ["no_predicates"] };
        }

        if (blocking.Any(reason => reason.StartsWith("unknown_", StringComparison.Ordinal)))
        {
            return new RemediationFeasibilityVerdictDto
            {
                Verdict = "inconclusive",
                BlockingReasons = blocking.Order(StringComparer.Ordinal).ToList(),
            };
        }

        if (satisfied == predicates.Count)
        {
            return new RemediationFeasibilityVerdictDto { Verdict = "feasible-within-verified-scope" };
        }

        return new RemediationFeasibilityVerdictDto
        {
            Verdict = "infeasible-within-verified-scope",
            BlockingReasons = blocking.Order(StringComparer.Ordinal).ToList(),
        };
    }
}