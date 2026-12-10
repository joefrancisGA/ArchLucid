using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.Serialization;

namespace ArchLucid.Application.InfraEvidence;

public static class AttackerSecurityStateBoundedReachabilityCheckpointCodec
{
    public static string Serialize(AttackerSecurityStateBoundedReachabilityResponse response) =>
        JsonSerializer.Serialize(response, AuditJsonSerializationOptions.Instance);

    public static AttackerSecurityStateBoundedReachabilityResponse? TryDeserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AttackerSecurityStateBoundedReachabilityResponse>(
                json,
                AuditJsonSerializationOptions.Instance);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}