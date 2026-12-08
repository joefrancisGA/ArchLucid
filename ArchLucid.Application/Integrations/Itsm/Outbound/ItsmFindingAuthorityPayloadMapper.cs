using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Serialization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Findings;
using ArchLucid.Application.Findings;

using ArchLucid.Core.Text;

namespace ArchLucid.Application.Integrations.Itsm.Outbound;

/// <summary>Maps persisted authority finding JSON to coarse ticket fields (no new projection schema).</summary>
internal static class ItsmFindingAuthorityPayloadMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        JsonSerializerOptions options = new(ContractJson.Default)
        {
            PropertyNameCaseInsensitive = true,
        };
        options.Converters.Add(new ArchitectureFindingJsonConverter());
        return options;
    }

    public static FindingClassification? TryGetClassification(JsonElement? typedPayload)
    {
        if (typedPayload is null || typedPayload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        return TryParseArchitectureFinding(typedPayload.Value)?.Classification;
    }

    public static bool AllowsAgentInventoryExport(FindingInspectResponse inspect, ScopeContext scope)
    {
        bool isAgentResult = InsightDensityFindingSourceClassifier.IsAgentArchitectureFinding(inspect.FindingType) &&
            !InsightDensityFindingSourceClassifier.IsInsightGeneratorFinding(inspect.FindingType);

        if (!isAgentResult && inspect.DecisionRuleId?.StartsWith("agent-", StringComparison.OrdinalIgnoreCase) != true)
            return true;

        if (inspect.TypedPayload is not { ValueKind: JsonValueKind.Object } payload)
            return false;

        ArchitectureFinding? finding = TryParseArchitectureFinding(payload);
        return DecisionGradeFindingExportFilter.IsVerifiedAgentFindingForExport(finding, inspect.RunId, scope);
    }

    public static FindingSeverity TryGetSeverity(JsonElement? typedPayload, FindingSeverity @default = FindingSeverity.Info)
    {
        if (typedPayload is null || typedPayload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return @default;

        ArchitectureFinding? parsed = TryParseArchitectureFinding(typedPayload.Value);
        return parsed?.Severity ?? @default;
    }

    public static (string Summary, string Description) BuildSummaryAndDescription(
        string findingId,
        Guid runId,
        JsonElement? typedPayload,
        string? decisionRuleName,
        IReadOnlyList<string> recommendedActions,
        string? assignedToUserId = null,
        DateTimeOffset? remediationDueUtc = null)
    {
        string summary = $"ArchLucid finding {findingId}";
        string description =
            $"ArchLucid correlation:{Environment.NewLine}" +
            $"- findingId: {findingId}{Environment.NewLine}" +
            $"- runId: {runId:N}{Environment.NewLine}" +
            $"Relative paths (no secrets): v1/architecture/review/{runId:N}/findings/{findingId}/evidence-chain";

        description = AppendRemediationAssignment(description, assignedToUserId, remediationDueUtc);

        if (typedPayload is null || typedPayload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return (summary, AppendDecisionAndActions(description, decisionRuleName, recommendedActions));

        ArchitectureFinding? parsed = TryParseArchitectureFinding(typedPayload.Value);

        if (parsed is null)
            return (summary, AppendDecisionAndActions(description, decisionRuleName, recommendedActions));

        string msg = parsed.Message.Trim();

        if (msg.Length > 0)
            summary = Truncate(msg, 240);

        string body = description + Environment.NewLine + Environment.NewLine + "Message:" + Environment.NewLine + msg;
        string? reasoning = parsed.ReasoningTrace?.Trim();

        if (!string.IsNullOrWhiteSpace(reasoning))
            body += Environment.NewLine + Environment.NewLine + "Reasoning:" + Environment.NewLine + reasoning;

        body = AppendDecisionAndActions(body, decisionRuleName ?? parsed.Category.Trim(), recommendedActions);
        return (Truncate(summary, 240), body);
    }

    private static string AppendDecisionAndActions(
        string description,
        string? decisionRuleName,
        IReadOnlyList<string> recommendedActions)
    {
        description += Environment.NewLine + Environment.NewLine + "Decision / category:" + Environment.NewLine
                         + (string.IsNullOrWhiteSpace(decisionRuleName)
                             ? "Decision rule was not stored."
                             : decisionRuleName.Trim());

        if (recommendedActions.Count is 0)
        {
            description += Environment.NewLine + Environment.NewLine + "Recommended actions:" + Environment.NewLine
                           + "Recommended actions were not stored.";

            return description;
        }

        description += Environment.NewLine + Environment.NewLine + "Recommended actions:";

        return recommendedActions.Where(action => !string.IsNullOrWhiteSpace(action)).Aggregate(description, (current, action) => current + (Environment.NewLine + "- " + action.Trim()));
    }

    public static string AppendRemediationAssignment(
        string description,
        string? assignedToUserId,
        DateTimeOffset? remediationDueUtc)
    {
        if (string.IsNullOrWhiteSpace(assignedToUserId) && remediationDueUtc is null)
            return description;

        description += Environment.NewLine + Environment.NewLine + "Remediation assignment:";

        if (!string.IsNullOrWhiteSpace(assignedToUserId))
            description += Environment.NewLine + "- assignedTo: " + assignedToUserId.Trim();

        if (remediationDueUtc is not null)
            description += Environment.NewLine + "- remediationDueUtc: " + remediationDueUtc.Value.ToString("O");

        return description;
    }

    private static string Truncate(string s, int max)
    {
        return UnicodeTextBoundary.ScalarPrefix(s, max);
    }

    // Authority JSON may emit default AgentType as 0 (undefined; Topology starts at 1).
    // Contract converters throw on that ordinal, so ticket fields are read from the object.
    private static ArchitectureFinding? TryParseArchitectureFinding(JsonElement payload)
    {
        if (payload.ValueKind is not JsonValueKind.Object)
            return null;

        try
        {
            ArchitectureFinding? parsed =
                JsonSerializer.Deserialize<ArchitectureFinding>(payload.GetRawText(), SerializerOptions);

            if (parsed is not null)
                return parsed;
        }
        catch (JsonException)
        {
        }

        return TryReadArchitectureFindingLenient(payload);
    }

    private static ArchitectureFinding TryReadArchitectureFindingLenient(JsonElement root)
    {
        ArchitectureFinding finding = new()
        {
            SourceAgentStored = false,
            SeverityStored = false,
            EnforcementTierStored = false,
        };

        if (TryGetStringIgnoreCase(root, "findingId", out string findingId))
            finding.FindingId = findingId;

        finding.Message = ReadMessageAliases(root);

        if (TryGetEnumIgnoreCase(root, "severity", out FindingSeverity severity))
        {
            finding.Severity = severity;
            finding.SeverityStored = true;
        }

        if (TryGetEnumIgnoreCase(root, "classification", out FindingClassification classification))
            finding.Classification = classification;

        if (TryGetStringIgnoreCase(root, "category", out string category))
            finding.Category = category;

        if (TryGetStringIgnoreCase(root, "reasoningTrace", out string reasoning))
            finding.ReasoningTrace = reasoning;

        return finding;
    }

    private static string ReadMessageAliases(JsonElement root)
    {
        foreach (string name in new[] { "message", "description", "title", "detail" })
        {
            if (TryGetStringIgnoreCase(root, name, out string value) && value.Length > 0)
                return value;
        }

        return string.Empty;
    }

    private static bool TryGetStringIgnoreCase(JsonElement root, string name, out string value)
    {
        if (TryGetPropertyIgnoreCase(root, name, out JsonElement property) &&
            property.ValueKind == JsonValueKind.String)
        {
            value = property.GetString() ?? string.Empty;
            return value.Length > 0;
        }

        value = string.Empty;
        return false;
    }

    private static bool TryGetEnumIgnoreCase<TEnum>(JsonElement root, string name, out TEnum value)
        where TEnum : struct, Enum
    {
        value = default;

        if (!TryGetPropertyIgnoreCase(root, name, out JsonElement property))
            return false;

        string? raw = property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number when property.TryGetInt32(out int numeric) =>
                numeric.ToString(CultureInfo.InvariantCulture),
            _ => null,
        };

        return raw is not null && DefinedEnum.TryParse(raw, ignoreCase: true, out value);
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement root, string name, out JsonElement property)
    {
        foreach (JsonProperty candidate in root.EnumerateObject())
        {
            if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                property = candidate.Value;
                return true;
            }
        }

        property = default;
        return false;
    }
}
