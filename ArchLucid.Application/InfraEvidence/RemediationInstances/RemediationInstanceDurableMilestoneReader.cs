using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>FND-144 read-model milestone from retained instance artifacts (not a state transition).</summary>
public static class RemediationInstanceDurableMilestoneReader
{
    public static DurableRemediationInstanceMilestone? TryRead(
        RemediationInstanceRecord instance,
        RemediationDeploymentProofReadback? deploymentProof)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (instance.InstanceId == Guid.Empty)
        {
            return null;
        }

        if (instance.CloudResourceId is not Guid resourceId || resourceId == Guid.Empty)
        {
            return null;
        }

        DurableRemediationInstanceMilestone? persisted = TryReadPersistedMilestone(instance);

        if (persisted is not null)
        {
            return persisted;
        }

        bool verificationPassed = RemediationInstanceVerificationJson.TryReadVerificationPassed(
            instance.VerificationResultJson,
            instance.VerificationSnapshotId ?? Guid.Empty);
        bool hasExecution = instance.ExecutionSnapshotId is Guid executionId && executionId != Guid.Empty;
        bool hasVerificationSnapshot = instance.VerificationSnapshotId is Guid verifyId && verifyId != Guid.Empty;

        string milestone = DurableRemediationMilestoneStatus.Unknown;

        if (verificationPassed && string.Equals(deploymentProof?.State, "current", StringComparison.Ordinal))
        {
            milestone = DurableRemediationMilestoneStatus.Verified;
        }
        else if (verificationPassed || hasVerificationSnapshot)
        {
            milestone = DurableRemediationMilestoneStatus.Deployed;
        }
        else if (hasExecution)
        {
            milestone = DurableRemediationMilestoneStatus.SourceCorrected;
        }

        return new DurableRemediationInstanceMilestone
        {
            InstanceId = instance.InstanceId,
            ResourceId = resourceId,
            MilestoneStatus = milestone,
        };
    }

    private static DurableRemediationInstanceMilestone? TryReadPersistedMilestone(RemediationInstanceRecord instance)
    {
        if (instance.VerificationResultJson is not { Length: > 0 and <= 65536 })
        {
            return null;
        }

        try
        {
            using JsonDocument json = JsonDocument.Parse(instance.VerificationResultJson);
            JsonElement root = json.RootElement;

            if (!root.TryGetProperty("durableMilestone", out JsonElement durable)
                || !durable.TryGetProperty("evaluation", out JsonElement evaluation)
                || !evaluation.TryGetProperty("instances", out JsonElement instances)
                || instances.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (JsonElement row in instances.EnumerateArray())
            {
                if (!row.TryGetProperty("instanceId", out JsonElement instanceIdElement)
                    || !instanceIdElement.TryGetGuid(out Guid instanceId)
                    || instanceId != instance.InstanceId)
                {
                    continue;
                }

                Guid resourceId = instance.CloudResourceId ?? Guid.Empty;
                string milestone = DurableRemediationMilestoneStatus.Unknown;

                if (row.TryGetProperty("milestoneStatus", out JsonElement statusElement)
                    && statusElement.ValueKind == JsonValueKind.String)
                {
                    milestone = statusElement.GetString() ?? milestone;
                }

                List<string> timelineGaps = TryReadTimelineGaps(durable, row);

                return new DurableRemediationInstanceMilestone
                {
                    InstanceId = instanceId,
                    ResourceId = resourceId,
                    MilestoneStatus = milestone,
                    TimelineAdvisoryGaps = timelineGaps,
                };
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static List<string> TryReadTimelineGaps(JsonElement durable, JsonElement instanceRow)
    {
        if (durable.TryGetProperty("timelineAdvisoryGaps", out JsonElement durableGaps)
            && durableGaps.ValueKind == JsonValueKind.Array)
        {
            return ReadStringArray(durableGaps);
        }

        if (instanceRow.TryGetProperty("timelineAdvisoryGaps", out JsonElement rowGaps)
            && rowGaps.ValueKind == JsonValueKind.Array)
        {
            return ReadStringArray(rowGaps);
        }

        return [];
    }

    private static List<string> ReadStringArray(JsonElement array) =>
        array.EnumerateArray()
            .Where(element => element.ValueKind == JsonValueKind.String)
            .Select(element => element.GetString())
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Select(static value => value!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
}