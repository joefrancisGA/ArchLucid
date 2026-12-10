using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchLucid.Application.InfraEvidence;

public static class Fnd156StatefulAuthorizationReceiptJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = false,
    };
}