using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
///     Bounded analysis-extension trace from deterministic triggers (TB-2411).
/// </summary>
public static class AdaptiveAnalysisDepthPlanner
{
    public static IReadOnlyList<AdaptiveAnalysisBudgetTraceEntry> Plan(
        IReadOnlyList<AdaptiveAnalysisBranchSignal> branches,
        int maxBudgetUnits)
    {
        ArgumentNullException.ThrowIfNull(branches);

        if (maxBudgetUnits <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBudgetUnits));
        }

        int remaining = maxBudgetUnits;
        List<AdaptiveAnalysisBudgetTraceEntry> trace = [];

        foreach (AdaptiveAnalysisBranchSignal branch in branches
                     .OfType<AdaptiveAnalysisBranchSignal>()
                     .OrderBy(static branch => branch.BranchKey, StringComparer.Ordinal))
        {
            AdaptiveAnalysisExtensionReason? trigger = ResolveTrigger(branch);

            if (trigger is null)
            {
                trace.Add(new AdaptiveAnalysisBudgetTraceEntry
                {
                    BranchKey = branch.BranchKey,
                    Reason = AdaptiveAnalysisExtensionReason.LowEvidenceCompleteness,
                    BudgetConsumedUnits = 0,
                    Extended = false,
                    StopOrCoverageStatement = "No extension trigger; branch covered at baseline depth.",
                });

                continue;
            }

            int cost = UnitCost(trigger.Value);

            if (remaining < cost)
            {
                trace.Add(new AdaptiveAnalysisBudgetTraceEntry
                {
                    BranchKey = branch.BranchKey,
                    Reason = AdaptiveAnalysisExtensionReason.BudgetExhausted,
                    BudgetConsumedUnits = 0,
                    Extended = false,
                    StopOrCoverageStatement =
                        "Analysis budget exhausted; high-severity uncertainty remains explicitly unresolved.",
                });

                continue;
            }

            remaining -= cost;

            trace.Add(new AdaptiveAnalysisBudgetTraceEntry
            {
                BranchKey = branch.BranchKey,
                Reason = trigger.Value,
                BudgetConsumedUnits = cost,
                Extended = true,
                StopOrCoverageStatement = "Extension applied; branch not pruned on model confidence alone.",
            });
        }

        return trace;
    }

    internal static AdaptiveAnalysisExtensionReason? ResolveTrigger(AdaptiveAnalysisBranchSignal branch)
    {
        if (branch.HasContradiction)
        {
            return AdaptiveAnalysisExtensionReason.Contradiction;
        }

        if (branch.InternetExposed)
        {
            return AdaptiveAnalysisExtensionReason.InternetExposure;
        }

        if (branch.PrivilegedIdentity)
        {
            return AdaptiveAnalysisExtensionReason.PrivilegedIdentity;
        }

        if (branch.RegulatedOrCrownJewelData)
        {
            return AdaptiveAnalysisExtensionReason.RegulatedOrCrownJewelData;
        }

        if (branch.CrossRegionWriteDependency)
        {
            return AdaptiveAnalysisExtensionReason.CrossRegionWriteDependency;
        }

        if (branch.CascadingDependency)
        {
            return AdaptiveAnalysisExtensionReason.CascadingDependency;
        }

        if (branch.EvidenceCompletenessRatio < 0.75m)
        {
            return AdaptiveAnalysisExtensionReason.LowEvidenceCompleteness;
        }

        return null;
    }

    private static int UnitCost(AdaptiveAnalysisExtensionReason reason) =>
        reason switch
        {
            AdaptiveAnalysisExtensionReason.Contradiction => 3,
            AdaptiveAnalysisExtensionReason.InternetExposure => 2,
            AdaptiveAnalysisExtensionReason.PrivilegedIdentity => 2,
            AdaptiveAnalysisExtensionReason.RegulatedOrCrownJewelData => 2,
            AdaptiveAnalysisExtensionReason.CrossRegionWriteDependency => 2,
            AdaptiveAnalysisExtensionReason.CascadingDependency => 2,
            AdaptiveAnalysisExtensionReason.LowEvidenceCompleteness => 1,
            AdaptiveAnalysisExtensionReason.BudgetExhausted => 0,
            _ => 1,
        };
}