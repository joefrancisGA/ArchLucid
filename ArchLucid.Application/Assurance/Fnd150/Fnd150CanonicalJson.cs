using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ArchLucid.Application.Assurance.Fnd150;

public static class Fnd150CanonicalJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = null,
        DictionaryKeyPolicy = null,
        WriteIndented = false,
    };

    public static byte[] CanonicalBytes(JsonElement value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Options));

    public static string Sha256Hex(JsonElement value) => Convert.ToHexStringLower(SHA256.HashData(CanonicalBytes(value)));
}