using System.Security.Cryptography;
using System.Text.Json;
using ArchLucid.Application.InfraEvidence.OperationalImpact;

const int MaxBytes = 4 * 1024 * 1024;
const string Scope = "fnd123-synthetic-operations";

try
{
    using Stream input = Console.OpenStandardInput();
    byte[] raw = new byte[MaxBytes + 1];
    int length = input.ReadAtLeast(raw, raw.Length, false);
    if (length > MaxBytes)
        throw new JsonException("Request exceeds the byte budget.");

    using JsonDocument document = JsonDocument.Parse(raw.AsMemory(0, length),
        new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 16 });
    JsonElement request = document.RootElement;
    RequireFields(request, "schemaVersion", "scope", "releaseSha", "suiteSha256", "nonce", "cases");
    if (request.GetProperty("schemaVersion").GetInt32() != 1 || request.GetProperty("scope").GetString() != Scope)
        throw new JsonException("Only version 1 synthetic requests are accepted.");

    RequireHex(request.GetProperty("releaseSha"), 40);
    RequireHex(request.GetProperty("suiteSha256"), 64);
    RequireHex(request.GetProperty("nonce"), 64);
    JsonElement cases = request.GetProperty("cases");
    if (cases.GetArrayLength() is < 1 or > 32)
        throw new JsonException("Invalid number of synthetic cases.");

    var seen = new HashSet<string>(StringComparer.Ordinal);
    var predictions = new List<object>(cases.GetArrayLength());
    foreach (JsonElement row in cases.EnumerateArray())
    {
        RequireFields(row, "caseId", "inputs");
        string caseId = ReadString(row.GetProperty("caseId"));
        if (!seen.Add(caseId))
            throw new JsonException("Duplicate case ID.");

        JsonElement values = row.GetProperty("inputs");
        RequireFields(values, "nodes", "removed", "protected", "maxCriticalOutages", "preflight", "rollback", "approval");
        var scenario = new OperationalScenario(values.GetProperty("nodes").EnumerateArray().Select(ReadNode).ToArray(),
            ReadStrings(values.GetProperty("removed")), TopologyComplete: true);
        var policy = new OperationalSafetyPolicy(ReadStrings(values.GetProperty("protected")),
            values.GetProperty("maxCriticalOutages").GetInt32(), ReadFlag(values.GetProperty("preflight")),
            ReadFlag(values.GetProperty("rollback")), ReadFlag(values.GetProperty("approval")));

        OperationalImpactAssessment assessment = OperationalImpactEvaluator.Assess(scenario);
        OperationalSafetyReview review = OperationalImpactEvaluator.Review(assessment, policy);
        predictions.Add(new
        {
            caseId,
            impact = new
            {
                services = assessment.Services.ToDictionary(p => p.Key, p => p.Value.ToString().ToLowerInvariant(), StringComparer.Ordinal),
                criticalOutages = new[] { assessment.MinimumCriticalOutages, assessment.MaximumCriticalOutages },
                safety = review.Decision.ToString().ToLowerInvariant(),
            },
        });
    }

    var response = new
    {
        schemaVersion = 1,
        requestSha256 = Convert.ToHexStringLower(SHA256.HashData(raw.AsSpan(0, length))),
        cases = predictions,
    };
    byte[] output = JsonSerializer.SerializeToUtf8Bytes(response);
    if (output.Length > MaxBytes)
        throw new JsonException("Response exceeds the byte budget.");

    using Stream stdout = Console.OpenStandardOutput();
    stdout.Write(output);
    return 0;
}
catch (Exception error) when (error is ArgumentException or JsonException or InvalidOperationException or FormatException or IOException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static OperationalDependencyNode ReadNode(JsonElement row)
{
    RequireFields(row, "id", "state", "critical", "requires");
    OperationalAvailability state = row.GetProperty("state").GetString() switch
    {
        "available" => OperationalAvailability.Available,
        "unavailable" => OperationalAvailability.Unavailable,
        "unknown" => OperationalAvailability.Unknown,
        _ => throw new JsonException("Invalid availability state."),
    };
    return new OperationalDependencyNode(ReadString(row.GetProperty("id")), state, row.GetProperty("critical").GetBoolean(),
        row.GetProperty("requires").EnumerateArray().Select(ReadStrings).ToArray());
}

static void RequireFields(JsonElement value, params string[] fields)
{
    var remaining = new HashSet<string>(fields, StringComparer.Ordinal);
    foreach (JsonProperty property in value.EnumerateObject())
    {
        if (!remaining.Remove(property.Name))
            throw new JsonException("Unexpected or duplicate field.");
    }

    if (remaining.Count != 0)
        throw new JsonException("Missing required field.");
}

static void RequireHex(JsonElement value, int length)
{
    string text = ReadString(value);
    if (text.Length != length || text.Any(c => c is not (>= '0' and <= '9' or >= 'a' and <= 'f')))
        throw new JsonException("Invalid request pin.");
}

static string ReadString(JsonElement value)
{
    string? text = value.GetString();
    if (text is not { Length: > 0 and <= 512 } || text.Trim() != text || text.Any(char.IsControl))
        throw new JsonException("Invalid request string.");

    return text;
}

static string[] ReadStrings(JsonElement rows) => rows.EnumerateArray().Select(ReadString).ToArray();

static bool? ReadFlag(JsonElement flag) => flag.ValueKind == JsonValueKind.Null ? null : flag.GetBoolean();
