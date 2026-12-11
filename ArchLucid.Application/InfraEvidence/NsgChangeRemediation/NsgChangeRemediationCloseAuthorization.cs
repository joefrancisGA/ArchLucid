using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

/// <summary>Authoritative close authorization for NSG session-containment findings (linked FND-008 runtime #10615).</summary>
public static class NsgChangeRemediationCloseAuthorization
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

            if (!root.TryGetProperty("nsgSessionContainmentClosureDecision", out JsonElement decision))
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

            failureMessage = "Automatic closure is not allowed for this session-containment finding.";
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }
}