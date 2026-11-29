using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

internal sealed class HistoricalCampaignExecution(IHistoricalCampaignAuthority authority, RecordedHistoricalReplay replay, TimeProvider time)
{
    internal async Task<Result> RunAsync(ProjectScopeKey scope, Plan plan, Item item, CancellationToken ct)
    {
        Result Stop(Disposition status, string reason) => new(item.Id, status, reason, time.GetUtcNow());
        if (item.Exposure != ImpactState.ConfirmedExposure || item.StageInventoryTruncated || item.ExposedStages.Count == 0)
            return Stop(Disposition.LineageUnresolved, "confirmed_stage_lineage_required");

        var input = await authority.ResolveReplayAsync(scope, plan, item, ct);
        if (input is null)
            return Stop(Disposition.HistoricalEvidenceUnavailable, "authorized_archived_recipe_unavailable");

        var identity = input.Trust.Source.Run;
        bool sourceMatches = item.Product switch
        {
            Product.Authority => identity.Product == HistoricalReplayProduct.ArchLucid && identity.RunId == item.SourceId,
            Product.SecureNow => identity.Product == HistoricalReplayProduct.SecureNow && identity.SnapshotId == item.SourceId,
            _ => false,
        };
        if (!sourceMatches || identity.Scope != scope || input.Grant.Run != identity || input.Grant.ActorId != plan.ActorId ||
            !IsDigest(input.Trust.DescriptorSha256) ||
            input.Descriptor.Versions is not { } originals || !IsolatedRecordedReplayWorker.IsImageId(input.CorrectedImage.ImageId))
            return Stop(Disposition.AuthorizationChanged, "archive_grant_or_source_binding_mismatch");

        var captured = HistoricalReplayDescriptorValidation.Freeze(input.Descriptor);
        if (captured is null)
            return Stop(Disposition.HistoricalEvidenceUnavailable, "archived_descriptor_malformed");
        input = input with { Descriptor = captured };
        var stages = SelectiveStagePlan.Build(item, captured, input.StageToIndexedRecord);
        if (stages is null)
            return Stop(Disposition.LineageUnresolved, "exact_stage_coverage_or_unaffected_checkpoint_unproven");

        string? replacementKey = plan.Defect.Signature.Kind switch
        {
            ComponentKind.Configuration => "configuration",
            ComponentKind.Policy => "policy",
            _ => null
        };
        byte[]? replacement = input.CorrectedInput?.ToArray();
        try
        {
            var corrected = input.CorrectedImage.Versions;
            if (replacementKey is null)
            {
                if (replacement is not null || corrected.EngineBuild != plan.Defect.CorrectedVersion ||
                    corrected.EngineBuild == originals.EngineBuild || corrected.ConfigurationVersion != originals.ConfigurationVersion ||
                    !string.Equals(input.CorrectedImage.ImageId, "sha256:" + plan.Defect.CorrectedSha256, StringComparison.OrdinalIgnoreCase))
                    return Stop(Disposition.HistoricalEvidenceUnavailable, "corrected_executable_does_not_match_confirmed_release");
            }
            else if (replacement is not { Length: > 0 and <= 1048576 } ||
                !string.Equals(Convert.ToHexString(SHA256.HashData(replacement)), plan.Defect.CorrectedSha256, StringComparison.OrdinalIgnoreCase) ||
                corrected.ConfigurationVersion != plan.Defect.CorrectedVersion ||
                corrected.ConfigurationVersion == originals.ConfigurationVersion || corrected.EngineBuild != originals.EngineBuild ||
                corrected.RuntimeVersion != originals.RuntimeVersion || corrected.DependencyVersion != originals.DependencyVersion)
                return Stop(Disposition.HistoricalEvidenceUnavailable, "corrected_policy_or_configuration_does_not_match_confirmed_release");

            RecordedReplayResult run = await replay.RevalidateAsync(input, stages, replacementKey is null
                ? null : new KeyValuePair<string, byte[]>(replacementKey, replacement!), ct);
            if (run.Outcome == RecordedReplayOutcome.SelectiveDisagreed)
                return Stop(Disposition.VerificationDisagreed, run.Reason);
            if (run.Outcome != RecordedReplayOutcome.SelectiveVerified || run.VerifiedOutput is not { } output ||
                run.CanPublish is not { } recheck)
                return Stop(run.Outcome == RecordedReplayOutcome.Rejected ? Disposition.AuthorizationChanged
                    : Disposition.HistoricalEvidenceUnavailable, run.Reason);

            if (!await recheck(ct))
                return Stop(Disposition.AuthorizationChanged, "artifact_grant_changed_before_output");
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(output);
            string hash = Convert.ToHexString(SHA256.HashData(bytes));
            CryptographicOperations.ZeroMemory(bytes);
            var retained = await authority.RetainCorrectedOutputAsync(scope, plan, item, input, output, hash, ct);
            if (!await recheck(ct))
                return Stop(Disposition.AuthorizationChanged, "artifact_grant_changed_after_output");
            if (retained is not { } reference || reference == Guid.Empty)
                return Stop(Disposition.HistoricalEvidenceUnavailable, "corrected_output_retention_unavailable");

            return new(item.Id, Disposition.VerifiedRevalidation, run.Reason, time.GetUtcNow(), input.Trust.DescriptorSha256,
                input.CorrectedImage.ImageId, stages.Reused, stages.Recomputed, hash, reference.ToString("D"));
        }
        finally
        {
            if (replacement is not null)
                CryptographicOperations.ZeroMemory(replacement);
        }
    }
}
