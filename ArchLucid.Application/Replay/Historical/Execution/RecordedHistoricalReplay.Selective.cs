using System.Text.Json;

using ArchLucid.Application.Replay.Historical.Campaigns;

using static ArchLucid.Application.Replay.Historical.Execution.RecordedReplayRecipe;

namespace ArchLucid.Application.Replay.Historical.Execution;

public sealed partial class RecordedHistoricalReplay
{
    internal Task<RecordedReplayResult> RevalidateAsync(IHistoricalCampaignAuthority.SourceEvidence source,
        SelectiveStagePlan plan, KeyValuePair<string, byte[]>? correctedInput, CancellationToken ct)
    {
        if (!source.Artifacts.IsBoundTo(source.Trust, source.Grant) || !approvals.Contains(source.CorrectedImage)
            || source.CorrectedImage.Mode != source.Grant.Mode || source.CorrectedImage.Product != source.Grant.Run.Product
            || source.Descriptor.Versions is not { } original
            || source.CorrectedImage.Versions.OutputSchema != original.OutputSchema
            || source.CorrectedImage.Versions.CanonicalizationVersion != original.CanonicalizationVersion)
            return Task.FromResult(new RecordedReplayResult(RecordedReplayOutcome.Rejected, source.Grant.Mode, "corrected_recipe_not_approved"));

        var session = new GovernedReadSession(source.Artifacts);
        return ReplayVerifiedAsync(source.Trust, source.Descriptor, source.Grant, session, session.RecheckAsync, ct,
            plan, source.CorrectedImage, correctedInput);
    }

    private async Task<RecordedReplayResult> RunSelectiveAsync(HistoricalReplayDescriptor descriptor,
        SelectiveStagePlan plan, RecordedReplayImage correction, KeyValuePair<string, byte[]>? correctedInput,
        RecordedReplayWorkerInput original, Dictionary<string, byte[]> captured,
        Func<CancellationToken, Task<bool>> authorize, CancellationToken ct)
    {
        RecordedReplayResult Result(RecordedReplayOutcome outcome, string reason) => new(outcome, original.Mode, reason);
        string[] allStages = [.. plan.Reused, .. plan.Recomputed];
        if (plan.Recomputed.Length == 0 || allStages.Distinct(StringComparer.Ordinal).Count() != descriptor.Stages.Count ||
            allStages.Length != descriptor.Stages.Count ||
            descriptor.Stages.Any(stage => !allStages.Contains(stage.StageId, StringComparer.Ordinal)))
            return Result(RecordedReplayOutcome.Rejected, "corrected_stage_plan_does_not_match_descriptor");

        var fullInputs = original.Inputs.ToDictionary(StringComparer.Ordinal);
        if (correctedInput is { } replacement)
        {
            if (replacement.Key is not ("policy" or "configuration") || !fullInputs.ContainsKey(replacement.Key))
                return Result(RecordedReplayOutcome.Rejected, "corrected_input_not_supported");
            fullInputs[replacement.Key] = replacement.Value;
        }
        var selectiveInputs = fullInputs.ToDictionary(StringComparer.Ordinal);

        foreach (string stage in plan.Reused)
        {
            if (stage == AgentStage)
            {
                selectiveInputs.Remove("typed");
                selectiveInputs.Remove("raw");
            }
            else if (stage == ToolStage)
                selectiveInputs.Remove("tool");
            else
                return Result(RecordedReplayOutcome.Unavailable, "checkpoint_shape_not_supported");

            selectiveInputs.Add("checkpoint:" + stage, captured["stage:" + stage]);
        }

        var selected = await worker.RunAsync(correction.ImageId, original with { Inputs = selectiveInputs }, ct);
        if (!await authorize(ct))
            return Result(RecordedReplayOutcome.Rejected, "authorization_changed_after_selective_run");

        if (!Valid(selected))
            return Result(RecordedReplayOutcome.Unavailable, "selective_output_unavailable");

        // A second isolated execution with no cached inputs is the control. This checks reuse equivalence,
        // not the truth of either engine's conclusions.
        var control = await worker.RunAsync(correction.ImageId, original with { Inputs = fullInputs }, ct);
        if (!await authorize(ct))
            return Result(RecordedReplayOutcome.Rejected, "authorization_changed_after_uncached_control");

        if (!Valid(control))
            return Result(RecordedReplayOutcome.Unavailable, "uncached_control_unavailable");

        try
        {
            bool matches = plan.Reused.All(stage => Equivalent(captured["stage:" + stage], selected!.Stages[stage]))
                && descriptor.Stages.All(stage => JsonElement.DeepEquals(selected!.Stages[stage.StageId], control!.Stages[stage.StageId]))
                && JsonElement.DeepEquals(selected!.Final, control!.Final);
            return matches
                ? Result(RecordedReplayOutcome.SelectiveVerified, "selective_matches_uncached_control") with
                {
                    VerifiedOutput = selected,
                    CanPublish = authorize,
                }
                : Result(RecordedReplayOutcome.SelectiveDisagreed, "selective_and_uncached_control_disagreed");
        }
        catch (JsonException)
        {
            return Result(RecordedReplayOutcome.Unavailable, "corrected_output_invalid");
        }

        bool Valid(RecordedReplayWorkerOutput? output) =>
            output?.Stages is { } values && values.Count == descriptor.Stages.Count &&
            descriptor.Stages.All(stage => values.TryGetValue(stage.StageId, out var value) &&
                value.ValueKind == JsonValueKind.Object && IsUnambiguous(value)) &&
            output.Final.ValueKind == JsonValueKind.Object && IsUnambiguous(output.Final);
    }
}
