using System.Text.Json;

using ArchLucid.Core.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public static class PilotIngressVerificationResultJson
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static string Augment(
        string baseResultJson,
        PathAnalysisEvidenceRecordV1? pathAnalysisEvidence,
        PilotTicketClosureDecisionV1? pilotClosureDecision)
    {
        if (pathAnalysisEvidence is null && pilotClosureDecision is null)
            return baseResultJson;

        using JsonDocument document = JsonDocument.Parse(baseResultJson);
        Dictionary<string, object?> payload = [];

        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            payload[property.Name] = property.Value.Clone();
        }

        if (pathAnalysisEvidence is not null)
            payload["pathAnalysisEvidence"] = pathAnalysisEvidence;

        if (pilotClosureDecision is not null)
            payload["pilotTicketClosureDecision"] = pilotClosureDecision;

        return JsonSerializer.Serialize(payload, SerializerOptions);
    }
}