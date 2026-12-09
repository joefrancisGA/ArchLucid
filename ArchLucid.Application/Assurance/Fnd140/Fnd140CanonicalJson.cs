using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ArchLucid.Application.Assurance.Fnd140;

public static class Fnd140CanonicalJson
{
    public static string Sha256Hex(JsonElement value)
    {
        byte[] canonical = CanonicalBytes(value);
        return Convert.ToHexStringLower(SHA256.HashData(canonical));
    }

    public static byte[] CanonicalBytes(JsonElement value)
    {
        using MemoryStream stream = new();
        WriteCanonical(stream, value);
        return stream.ToArray();
    }

    private static void WriteCanonical(Stream stream, JsonElement value)
    {
        using Utf8JsonWriter writer = new(stream, new JsonWriterOptions { SkipValidation = false });
        WriteValue(writer, value);
        writer.Flush();
    }

    private static void WriteValue(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (JsonProperty property in value.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    WriteValue(writer, property.Value);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (JsonElement item in value.EnumerateArray())
                    WriteValue(writer, item);

                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteStringValue(value.GetString());
                break;
            case JsonValueKind.Number:
                if (value.TryGetInt64(out long integer))
                {
                    writer.WriteNumberValue(integer);
                }
                else
                {
                    // Preserve numeric token exactly (avoid lossy floating-point conversion).
                    writer.WriteRawValue(value.GetRawText(), skipInputValidation: false);
                }

                break;
            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;
            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;
            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;
            default:
                throw new InvalidOperationException("Unsupported JSON value kind for canonical encoding.");
        }
    }

    public static string Utf8LowerHex(byte[] bytes) => Convert.ToHexStringLower(bytes);

    public static string AsciiCanonicalString(JsonElement value) => Encoding.UTF8.GetString(CanonicalBytes(value));
}