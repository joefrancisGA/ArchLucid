using ArchLucid.Core.Comparison;
using ArchLucid.Core.Manifest.Sections;
using ArchLucid.Decisioning.Models;

namespace ArchLucid.Decisioning.Comparison;

public sealed partial class ComparisonService
{
    private static void CompareDecisions(ManifestDocument baseM, ManifestDocument targetM, ComparisonResult result)
    {
        HashSet<string> ambiguousKeys = new(StringComparer.Ordinal);
        Dictionary<string, ResolvedArchitectureDecision> baseMap =
            BuildUniqueDecisionMap(baseM.Decisions, result, "Decisions(base)", ambiguousKeys);
        Dictionary<string, ResolvedArchitectureDecision> targetMap =
            BuildUniqueDecisionMap(targetM.Decisions, result, "Decisions(target)", ambiguousKeys);

        foreach (string key in baseMap.Keys.Union(targetMap.Keys).Except(ambiguousKeys, StringComparer.Ordinal))
        {
            baseMap.TryGetValue(key, out ResolvedArchitectureDecision? b);
            targetMap.TryGetValue(key, out ResolvedArchitectureDecision? t);

            if (b is null)

                result.DecisionChanges.Add(new DecisionDelta { DecisionKey = key, TargetValue = t!.SelectedOption, ChangeType = "Added" });

            else if (t is null)

                result.DecisionChanges.Add(new DecisionDelta { DecisionKey = key, BaseValue = b.SelectedOption, ChangeType = "Removed" });

            else if (!string.Equals(b.SelectedOption, t.SelectedOption, StringComparison.Ordinal))

                result.DecisionChanges.Add(new DecisionDelta
                {
                    DecisionKey = key, BaseValue = b.SelectedOption, TargetValue = t.SelectedOption, ChangeType = "Modified"
                });
        }
    }
}
