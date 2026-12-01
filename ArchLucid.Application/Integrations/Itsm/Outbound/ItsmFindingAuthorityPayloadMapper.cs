using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Merge;

namespace ArchLucid.Application.Integrations.Itsm.Outbound;

/// <summary>Maps persisted authority finding JSON to coarse ticket fields (no new projection schema).</summary>
internal static class ItsmFindingAuthorityPayloadMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNameCaseInsensitive = true };

    public static FindingClassification? TryGetClassification(JsonElement? typedPayload)
    {
        if (typedPayload is null || typedPayload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        try
        {
            ArchitectureFinding? parsed = JsonSerializer.Deserialize<ArchitectureFinding>(typedPayload.Value.GetRawText(), SerializerOptions);

            return parsed?.Classification;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool AllowsAgentInventoryExport(FindingInspectResponse inspect, ScopeContext scope)
    {
        bool isAgentResult = InsightDensityFindingSourceClassifier.IsAgentArchitectureFinding(inspect.FindingType) &&
            !InsightDensityFindingSourceClassifier.IsInsightGeneratorFinding(inspect.FindingType);
        if (!isAgentResult && inspect.DecisionRuleId?.StartsWith("agent-", StringComparison.OrdinalIgnoreCase) != true)
            return true;

        if (inspect.TypedPayload is not { ValueKind: JsonValueKind.Object } payload)
            return false;

        try
        {
            ArchitectureFinding? finding = payload.Deserialize<ArchitectureFinding>(SerializerOptions);
            return finding?.InventoryVerification is { } receipt &&
                receipt.TenantId == scope.TenantId && receipt.WorkspaceId == scope.WorkspaceId &&
                receipt.ProjectId == scope.ProjectId &&
                AgentArchitectureFindingEmissionGate.HasIndependentAuthority(finding, inspect.RunId.ToString("D"));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static FindingSeverity TryGetSeverity(JsonElement? typedPayload, FindingSeverity @default = FindingSeverity.Info)
    {
        if (typedPayload is null || typedPayload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return @default;

        try
        {
            ArchitectureFinding? parsed = JsonSerializer.Deserialize<ArchitectureFinding>(typedPayload.Value.GetRawText(), SerializerOptions);

            return parsed?.Severity ?? @default;
        }
        catch (JsonException)
        {
            return @default;
        }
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

        try
        {
            ArchitectureFinding? parsed = JsonSerializer.Deserialize<ArchitectureFinding>(typedPayload.Value.GetRawText(), SerializerOptions);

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
        catch (JsonException)
        {
            return (summary, AppendDecisionAndActions(description, decisionRuleName, recommendedActions));
        }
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
        return s.Length <= max ? s : s[..max];
    }
}
