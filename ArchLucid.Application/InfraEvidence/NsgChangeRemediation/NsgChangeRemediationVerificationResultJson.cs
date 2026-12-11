using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

public static class NsgChangeRemediationVerificationResultJson
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Augment(
        string baseResultJson,
        NsgChangeRemediationVerificationVerdictV1? verdict,
        NsgSessionContainmentClosureDecisionV1? containmentClosureDecision)
    {
        if (verdict is null && containmentClosureDecision is null)
            return baseResultJson;

        using JsonDocument document = JsonDocument.Parse(baseResultJson);
        Dictionary<string, object?> payload = [];

        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            payload[property.Name] = property.Value.Clone();
        }

        if (verdict is not null)
            payload["nsgChangeRemediationVerification"] = verdict;

        if (containmentClosureDecision is not null)
            payload["nsgSessionContainmentClosureDecision"] = containmentClosureDecision;

        return JsonSerializer.Serialize(payload, SerializerOptions);
    }
}