using ArchLucid.Application.Replay.Historical.Execution;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Recompute the dependency closure; a signed recipe alone is not evidence that an upstream stage is unaffected.</summary>
internal sealed record SelectiveStagePlan(string[] Recomputed, string[] Reused)
{
    internal static SelectiveStagePlan? Build(Item item, HistoricalReplayDescriptor descriptor,
        IReadOnlyDictionary<string, string> stageToRecord)
    {
        if (item.StageInventoryTruncated || item.ExposedStages.Count == 0 ||
            descriptor.Stages.Count != stageToRecord.Count ||
            descriptor.Stages.Any(stage => !stageToRecord.ContainsKey(stage.StageId)) ||
            stageToRecord.Values.Distinct(StringComparer.Ordinal).Count() != stageToRecord.Count ||
            item.ExposedStages.Except(stageToRecord.Values, StringComparer.Ordinal).Any())
            return null;

        var changed = descriptor.Stages.Where(stage => item.ExposedStages.Contains(stageToRecord[stage.StageId], StringComparer.Ordinal))
            .Select(stage => stage.StageId).ToHashSet(StringComparer.Ordinal);
        bool expanded;
        do
        {
            expanded = false;
            foreach (var stage in descriptor.Stages)
                if (stage.Dependencies.Any(changed.Contains))
                    expanded |= changed.Add(stage.StageId);
        } while (expanded);

        // Non-deterministic sources can only be re-materialized as recorded inputs. They are not rerun as corrected engines.
        if (descriptor.Stages.Any(stage => changed.Contains(stage.StageId) && stage.Kind != HistoricalStageKind.Deterministic))
            return null;

        // Unproven stages cannot be named as reused. Recipes without verified unaffected upstreams remain eligible
        // only when the uncertain stage itself is an affected deterministic stage.
        var unchanged = descriptor.Stages.Where(stage => !changed.Contains(stage.StageId)).Select(stage => stage.StageId).ToArray();
        if (unchanged.Any(stage => !item.UnaffectedStages.Contains(stageToRecord[stage], StringComparer.Ordinal)))
            return null;

        // Only these vetted recipe stages support the retained output shape; no arbitrary checkpoint dispatch.
        if (unchanged.Any(stage => stage is not (RecordedReplayRecipe.AgentStage or RecordedReplayRecipe.ToolStage)))
            return null;

        return new(changed.Order(StringComparer.Ordinal).ToArray(), unchanged.Order(StringComparer.Ordinal).ToArray());
    }
}
