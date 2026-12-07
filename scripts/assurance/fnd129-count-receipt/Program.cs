using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Assurance.Fnd129;

const string Scope = "fnd129-synthetic-posture";
const string Disrupted = "loss-duplicate-late-and-negative-dependency";
const string Gradual = "six-month-gradual-deterioration";
const int MaxRequestBytes = 128 * 1024;
const int MaxSequence = 96;
string[] facts = [];

try
{
    Require(args.Length is >= 1 and <= 3 && IsHexPin(args[0], 64),
        "Expected the reviewed suite SHA-256, optional product, and optional world.");
    string product = args.Length >= 2 ? args[1] : "ArchLucid";
    Require(product is "ArchLucid" or "SecureNow", "Unsupported count receipt product.");
    string worldId = args.Length == 3 ? args[2] : Disrupted;
    Require(worldId is Disrupted or Gradual, "Unsupported count receipt world.");
    bool gradual = worldId == Gradual;
    facts = gradual ? ["a", "b", "c", "d", "e", "f"] : ["edge", "route", "service", "unrelated"];
    int[] days = gradual ? [0, 30, 60, 90, 120, 150, 180] : [0, 1, 2, 3, 4];
    string revision = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(entry => entry.Key == "EngineRevision").Value ?? "";
    Require(IsHexPin(revision, 40), "Build with EngineRevision set to the exact source commit.");

    using var standardInput = Console.OpenStandardInput();
    byte[] buffer = new byte[MaxRequestBytes + 1];
    int length = standardInput.ReadAtLeast(buffer, buffer.Length, false);
    Require(length is > 0 and <= MaxRequestBytes, "Input is empty or exceeds the byte limit.");
    var raw = buffer.AsMemory(0, length);
    using var document = JsonDocument.Parse(raw);
    var request = document.RootElement;
    Shape(request, "schemaVersion", "scope", "suiteSha256", "releaseSha", "product", "worlds", "limits");
    Require(request.GetProperty("schemaVersion").GetInt32() == 1 &&
        request.GetProperty("scope").GetString() == Scope &&
        request.GetProperty("product").GetString() == product &&
        request.GetProperty("releaseSha").GetString() == revision &&
        request.GetProperty("suiteSha256").GetString() == args[0], "Request does not match the product, scope, revision or suite pin.");

    var world = request.GetProperty("worlds").EnumerateArray().Single(item => item.GetProperty("id").GetString() == worldId);
    Shape(world, "id", "facts", "exposures", "policy", "checkpoints");
    Require(ReadFacts(world.GetProperty("facts")).SetEquals(facts), "Unsupported count world fact set.");
    var exposures = world.GetProperty("exposures").EnumerateArray().ToArray();
    string[][][]? gradualPaths = null;
    if (gradual)
    {
        Require(exposures.Length == facts.Length, "Unexpected number of gradual exposure assets.");
        gradualPaths = new string[facts.Length][][];
        for (int asset = 0; asset < facts.Length; asset++)
        {
            string fact = facts[asset];
            var paths = ReadPaths(exposures[asset], fact);
            Require(paths.Length == (asset == 0 ? 2 : 1) && paths[0].SequenceEqual([fact]) &&
                (asset != 0 || paths[1].SequenceEqual(["a", "b"])), "Unsupported gradual exposure paths.");
            gradualPaths[asset] = paths;
        }
    }
    else
    {
        var paths = ReadPaths(exposures.Single(), "newly-possible");
        Require(paths.Length == 1 && paths[0].SequenceEqual(["edge", "route", "service"]),
            "Unsupported disrupted exposure path.");
    }

    var frames = world.GetProperty("checkpoints");
    Require(frames.GetArrayLength() == days.Length, "The selected world requires every checkpoint.");
    HashSet<string> present = new(StringComparer.Ordinal);
    Dictionary<int, (string Fact, bool Present)> seen = new();
    List<Checkpoint> measured = [];
    var secureNow = product == "SecureNow" ? new SecureNowCountProjection() : null;
    int through = 0;
    for (int index = 0; index < days.Length; index++)
    {
        int day = days[index];
        var frame = frames[index];
        Shape(frame, "day", "scoreVersion", "coverage", "deliveries", "reconciliation");
        Require(frame.GetProperty("day").GetInt32() == day && frame.GetProperty("coverage").GetBoolean() &&
            frame.GetProperty("scoreVersion").GetString() == "v1", "Unsupported order, incomplete coverage or changed model.");
        var reconciliation = frame.GetProperty("reconciliation");
        bool reconciled = reconciliation.ValueKind != JsonValueKind.Null;
        Require(day != 0 || reconciled, "The initial checkpoint must reconcile trusted inventory.");
        if (reconciled)
        {
            Shape(reconciliation, "present", "throughSequence");
            int watermark = reconciliation.GetProperty("throughSequence").GetInt32();
            Require(watermark >= through && watermark <= MaxSequence, "Invalid reconciliation watermark.");
            present = ReadFacts(reconciliation.GetProperty("present"));
            through = watermark;
        }

        foreach (var delivery in frame.GetProperty("deliveries").EnumerateArray())
        {
            Shape(delivery, "sequence", "fact", "present");
            int sequence = delivery.GetProperty("sequence").GetInt32();
            string fact = delivery.GetProperty("fact").GetString() ?? "";
            bool included = delivery.GetProperty("present").GetBoolean();
            Require(sequence is >= 1 and <= MaxSequence && facts.Contains(fact, StringComparer.Ordinal), "Unsupported delivery.");
            var payload = (fact, included);
            Require(seen.TryAdd(sequence, payload) || seen[sequence] == payload, "A sequence was reused with conflicting facts.");
            Require(!reconciled || sequence <= through, "A reconciliation checkpoint contains an unbound delivery.");
            if (sequence <= through)
                continue;

            Require(sequence == through + 1, "Delivery gap without trusted reconciliation.");
            if (included)
                present.Add(fact);
            else
                present.Remove(fact);
            through = sequence;
        }

        int count = secureNow is not null
            ? await secureNow.CountAsync(present, day, frame, gradualPaths)
            : gradualPaths is not null
                ? GradualDiagramProjection.Count(present, day, gradualPaths)
                : DisruptedDiagramProjection.Count(present, day);
        measured.Add(new(day, count));
    }

    Console.WriteLine(JsonSerializer.Serialize(new
    {
        schemaVersion = 1,
        scope = Scope,
        product,
        worldId,
        metric = "distinct-modeled-asset-count",
        releaseSha = revision,
        suiteSha256 = args[0],
        requestSha256 = Convert.ToHexStringLower(SHA256.HashData(raw.Span)),
        checkpoints = measured,
    }, JsonSerializerOptions.Web));
    return 0;
}
catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or JsonException
    or KeyNotFoundException or FormatException)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

HashSet<string> ReadFacts(JsonElement value)
{
    HashSet<string> result = new(StringComparer.Ordinal);
    foreach (var item in value.EnumerateArray())
    {
        string fact = item.GetString() ?? "";
        Require(facts.Contains(fact, StringComparer.Ordinal) && result.Add(fact), "Unknown or duplicate inventory fact.");
    }

    return result;
}

static string[][] ReadPaths(JsonElement exposure, string identity)
{
    Shape(exposure, "id", "weight", "critical", "paths");
    Require(exposure.GetProperty("id").GetString() == identity, "Unexpected modeled asset identity.");
    return exposure.GetProperty("paths").EnumerateArray()
        .Select(path => path.EnumerateArray().Select(node => node.GetString() ?? "").ToArray()).ToArray();
}

static void Shape(JsonElement value, params string[] members) =>
    Require(value.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)
        .SequenceEqual(members.Order(StringComparer.Ordinal), StringComparer.Ordinal), "Unexpected request fields.");

static bool IsHexPin(string value, int length) =>
    value.Length == length && value.All(char.IsAsciiHexDigitLower);

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidDataException(message);
}

internal sealed record Checkpoint(int Day, int DistinctModeledAssetCount);
