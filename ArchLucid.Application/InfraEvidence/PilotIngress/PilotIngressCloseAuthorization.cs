using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

/// <summary>FND-201 authoritative close authorization from persisted verification evidence.</summary>
public static class PilotIngressCloseAuthorization
{
    public static bool TryAuthorizeAutomaticClose(string? verificationResultJson, out string? failureMessage)
    {
        failureMessage = null;

        if (string.IsNullOrWhiteSpace(verificationResultJson))
            return true;

        try
        {
            using JsonDocument document = JsonDocument.Parse(verificationResultJson);
            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("pilotTicketClosureDecision", out JsonElement decision))
                return true;

            if (decision.TryGetProperty("automaticClosureAllowed", out JsonElement allowed)
                && allowed.ValueKind == JsonValueKind.True)
                return true;

            if (decision.TryGetProperty("operatorMessage", out JsonElement message)
                && message.ValueKind == JsonValueKind.String)
            {
                failureMessage = message.GetString();
                return false;
            }

            if (decision.TryGetProperty("denialCode", out JsonElement code) && code.ValueKind == JsonValueKind.String)
            {
                failureMessage = code.GetString();
                return false;
            }

            failureMessage = "Automatic closure is not allowed for this pilot finding.";
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }
}