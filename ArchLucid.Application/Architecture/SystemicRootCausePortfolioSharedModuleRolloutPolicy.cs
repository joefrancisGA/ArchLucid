namespace ArchLucid.Application.Architecture;

/// <summary>FND-147: concentration coupling when verified shared-module preference is active on portfolio compare.</summary>
internal static class SystemicRootCausePortfolioSharedModuleRolloutPolicy
{
    internal static void AppendRolloutAdvisoryGaps(
        bool sharedModulePreferenceActive,
        IReadOnlyList<string> secondOrderAdvisoryGaps,
        List<string> advisoryGaps)
    {
        if (!sharedModulePreferenceActive)
        {
            return;
        }

        if (secondOrderAdvisoryGaps.Any(static gap => gap.StartsWith("concentration_definite:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("shared_module_rollout_concentration_risk");
        }

        if (secondOrderAdvisoryGaps.Any(static gap =>
                string.Equals(gap, "concentration_graph_unavailable", StringComparison.Ordinal)
                || string.Equals(gap, "concentration_scenario_unavailable", StringComparison.Ordinal)
                || string.Equals(gap, "operational_dependency_graph_unavailable_for_second_order", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("shared_module_rollout_concentration_unavailable");
        }
    }
}