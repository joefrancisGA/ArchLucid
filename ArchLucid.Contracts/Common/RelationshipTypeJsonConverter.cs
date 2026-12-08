using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Common;

/// <summary>
///     Deserializes <see cref="RelationshipType" /> from enum names, integers, and common live-LLM aliases.
/// </summary>
public sealed class RelationshipTypeJsonConverter : JsonConverter<RelationshipType>
{
    public override RelationshipType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return DefinedEnumStringReader.ReadNumberTokenAsDefinedOrdinal<RelationshipType>(
                ref reader,
                ordinal => new JsonException($"Unknown relationship type value '{ordinal}'."),
                () => new JsonException("Invalid relationship type number."));

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected string or number for relationship type.");

        string? raw = reader.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException($"Unknown relationship type value '{raw}'.");

        if (DefinedEnumStringReader.TryParse(raw, out RelationshipType parsed))
            return parsed;

        string normalized = raw.Trim().ToLowerInvariant().Replace("_", " ").Replace("-", " ");

        return normalized switch
        {
            "calls" or "call" or "invoke" or "uses" or "depends on" or "connects to" or "dependency" => RelationshipType.Calls,
            "reads from" or "read from" or "reads" or "read" or "query" or "queries" => RelationshipType.ReadsFrom,
            "writes to" or "write to" or "writes" or "write" or "persist" or "stores" => RelationshipType.WritesTo,
            "publishes to" or "publish to" or "publishes" or "publish" or "emit" or "emits" => RelationshipType.PublishesTo,
            "subscribes to" or "subscribe to" or "subscribes" or "subscribe" or "consume" or "consumes" => RelationshipType.SubscribesTo,
            "authenticates with" or "authenticate with" or "auth" or "authenticates" => RelationshipType.AuthenticatesWith,
            "invokes tool" or "invoke tool" or "tool invocation" or "invokes mcp" or "invoke mcp" or "mcp tool" => RelationshipType.InvokesTool,
            _ => throw new JsonException($"Unknown relationship type value '{raw}'."),
        };
    }

    public override void Write(Utf8JsonWriter writer, RelationshipType value, JsonSerializerOptions options) =>
        writer.WriteStringValue(ContractCollectionDefaults.RequireDefinedEnum(value).ToString());
}
