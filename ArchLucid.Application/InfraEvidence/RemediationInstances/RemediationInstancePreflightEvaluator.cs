using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPatterns;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public static class RemediationInstancePreflightEvaluator
{
    public static RemediationInstancePreflightResult Evaluate(
        ScopeContext scope,
        RemediationInstanceRecord instance,
        RemediationPatternVersionRecord patternVersion,
        RemediationPatternMatchResultRecord? activeMatch,
        bool hasActiveException,
        AzureInventorySnapshotDetailReadModel? snapshotDetail)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(patternVersion);

        List<string> blockers = [];

        if (activeMatch is null)
        {
            blockers.Add("No active remediation pattern match exists for the finding.");
        }
        else if (activeMatch.MatchKind == RemediationPatternMatchKind.Conflict)
        {
            blockers.Add("Remediation pattern match conflict must be resolved before preflight.");
        }
        else if (!RemediationInstanceGuard.IsStrongMatch(activeMatch.MatchKind))
        {
            blockers.Add("Only ExactMatch or ProbableMatch patterns may be used for remediation instances.");
        }

        if (!RemediationPatternFactoryGuard.TryValidateForFactoryUse(patternVersion, out string? factoryRejection))
            blockers.Add(factoryRejection!);

        if (!hasActiveException)
            blockers.Add("An active operational security exception is required before remediation preflight.");

        if (!RemediationInstanceGuard.TryParsePatternContent(patternVersion, out RemediationPatternVersionContent? content, out string? parseError))
        {
            blockers.Add(parseError!);
        }
        else if (content is not null
                 && (instance.AutomationLevel is RemediationAutomationLevel.SemiAutomated
                     or RemediationAutomationLevel.Automated)
                 && !RemediationInstanceGuard.HasRollbackDefinition(content))
        {
            blockers.Add("Rollback definition is required for SemiAutomated or Automated remediation patterns.");
        }

        Guid cloudResourceId = instance.CloudResourceId.GetValueOrDefault();
        AzureInventoryResourceRecord? resource = null;

        if (instance.CloudResourceId == Guid.Empty)
            blockers.Add("Target cloud resource ID is invalid.");
        else if (cloudResourceId != Guid.Empty)
        {
            resource = snapshotDetail?.Resources.FirstOrDefault(row => row.CloudResourceId == cloudResourceId);

            if (resource is null)
                blockers.Add("Target cloud resource is not present in the preflight snapshot.");
        }

        bool productionTagged = DetectProductionTag(snapshotDetail, resource);

        bool passed = blockers.Count == 0;

        return new RemediationInstancePreflightResult
        {
            Passed = passed,
            Blockers = blockers,
            ProductionTagged = productionTagged,
            ResultJson = JsonSerializer.Serialize(new
            {
                passed,
                blockers,
                productionTagged,
                snapshotId = snapshotDetail?.Header.SnapshotId,
                targetCloudResourceId = instance.CloudResourceId,
            }),
        };
    }

    internal static bool MatchesRecordedTarget(string? resultJson, Guid? expectedTarget)
    {
        if (string.IsNullOrWhiteSpace(resultJson) || expectedTarget == Guid.Empty)
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(resultJson);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("passed", out JsonElement passed)
                || passed.ValueKind != JsonValueKind.True
                || !root.TryGetProperty("targetCloudResourceId", out JsonElement target))
                return false;

            return expectedTarget is null
                ? target.ValueKind == JsonValueKind.Null
                : target.ValueKind == JsonValueKind.String
                    && target.TryGetGuid(out Guid value) && value == expectedTarget.Value;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool DetectProductionTag(
        AzureInventorySnapshotDetailReadModel? snapshotDetail,
        AzureInventoryResourceRecord? resource)
    {
        if (snapshotDetail is null || resource is null)
            return false;

        IEnumerable<AzureInventoryTagReadModel> tags = snapshotDetail.Tags
            .Where(tag => tag.ResourceRowId == resource.ResourceRowId);

        return tags.Any(tag =>
            string.Equals(tag.TagKey, "environment", StringComparison.OrdinalIgnoreCase)
                && string.Equals(tag.TagValue, "production", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag.TagKey, "production", StringComparison.OrdinalIgnoreCase)
                && string.Equals(tag.TagValue, "true", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class RemediationInstancePreflightResult
{
    public bool Passed
    {
        get;
        init;
    }

    public IReadOnlyList<string> Blockers
    {
        get;
        init;
    } = [];

    public bool ProductionTagged
    {
        get;
        init;
    }

    public string ResultJson
    {
        get;
        init;
    } = string.Empty;
}
