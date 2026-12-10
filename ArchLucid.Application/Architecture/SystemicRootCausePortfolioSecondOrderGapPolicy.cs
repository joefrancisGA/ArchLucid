using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-149 second-order gap formatting and hard-block rules for portfolio compare.</summary>
internal static class SystemicRootCausePortfolioSecondOrderGapPolicy
{
    internal static string? TryFormatSharedFailureDomainGap(
        FailureDomainIndependenceAdvisoryResponse advisory,
        string primaryNodeId,
        string standbyNodeId)
    {
        if (!string.Equals(advisory.Verdict, "shared", StringComparison.Ordinal))
        {
            return null;
        }

        string pairKey = $"{primaryNodeId}+{standbyNodeId}";
        bool hasConfirmed = advisory.SharedDependencies.Any(static row =>
            string.Equals(row.ProvenanceBasis, "confirmed", StringComparison.Ordinal));

        string prefix = hasConfirmed ? "shared_failure_domain" : "shared_failure_domain_hypothesis";

        return $"{prefix}:{pairKey}";
    }

    internal static bool BlocksRecommendation(IReadOnlyList<string> gaps) =>
        gaps.Any(static gap =>
            gap.StartsWith("concentration_definite:", StringComparison.Ordinal)
            || (gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)
                && !gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal)));

    internal static bool RequiresHumanApprovalForReadyOption(IReadOnlyList<string> gaps) =>
        gaps.Any(static gap =>
            gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal)
            || (gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)
                && !gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal))
            || gap.StartsWith("concentration_definite:", StringComparison.Ordinal)
            || gap.StartsWith("concentration_completeness:", StringComparison.Ordinal)
            || gap.StartsWith("privilege_concentration:", StringComparison.Ordinal)
            || gap.StartsWith("privilege_concentration_hypothesis:", StringComparison.Ordinal)
            || gap.StartsWith("attack_path_counterfactual:", StringComparison.Ordinal)
            || gap.StartsWith("attack_path_incremental:unresolved:", StringComparison.Ordinal)
            || gap.StartsWith("attack_path_hop_invalidation:", StringComparison.Ordinal)
            || gap.StartsWith("portfolio_dependency_edge_invalidation:", StringComparison.Ordinal)
            || gap.StartsWith("portfolio_dependency_edge_invalidation_transitive:", StringComparison.Ordinal));

    internal static void AppendAdvisoryGapCodes(IReadOnlyList<string> secondOrderGaps, List<string> advisoryGaps)
    {
        if (secondOrderGaps.Any(static gap =>
                gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)
                && !gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_shared_failure_domain");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_shared_failure_domain_hypothesis");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("concentration_definite:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_concentration_risk");
        }

        if (RequiresHumanApprovalForReadyOption(secondOrderGaps))
        {
            advisoryGaps.Add("second_order_human_approval_required");
        }

        if (BlocksRecommendation(secondOrderGaps))
        {
            advisoryGaps.Add("second_order_lower_concentration_alternatives_considered");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("privilege_concentration:", StringComparison.Ordinal)
                && !gap.StartsWith("privilege_concentration_hypothesis:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_privilege_concentration");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("privilege_concentration_hypothesis:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_privilege_concentration_hypothesis");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("attack_path_counterfactual:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_attack_path_counterfactual");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("attack_path_incremental:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_attack_path_incremental_invalidation");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("attack_path_hop_invalidation:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_portfolio_action_hop_invalidation");
        }

        if (secondOrderGaps.Any(static gap => gap.StartsWith("portfolio_dependency_edge_invalidation:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_portfolio_dependency_edge_invalidation");
        }

        if (secondOrderGaps.Any(static gap =>
                gap.StartsWith("portfolio_dependency_edge_invalidation_transitive:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_portfolio_dependency_edge_invalidation_transitive");
        }
    }

    internal static void AppendConcentrationDeltaAdvisoryGap(
        IReadOnlyList<SystemicRootCausePortfolioConcentrationContingencyDelta> deltas,
        List<string> advisoryGaps)
    {
        if (deltas.Count > 0)
        {
            advisoryGaps.Add("second_order_fnd148_contingency_delta_bound");
        }
    }
}