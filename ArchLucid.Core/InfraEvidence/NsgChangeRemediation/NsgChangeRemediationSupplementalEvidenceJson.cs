using System.Text.Json;

namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

public static class NsgChangeRemediationSupplementalEvidenceJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static bool TryDeserialize(string? json, out NsgChangeRemediationEvidenceV1? evidence)
    {
        evidence = null;

        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            evidence = JsonSerializer.Deserialize<NsgChangeRemediationEvidenceV1>(json, Options);

            return evidence is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}