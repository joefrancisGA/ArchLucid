using System.Reflection;
using System.Text.Json;

using ArchLucid.Assurance.Fnd140;

const string Scope = "fnd140-synthetic-risk-acceptance";
const int MaxRequestBytes = 4 * 1024 * 1024;

try
{
    string[] commandArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
    string? suitePin = commandArgs.Length >= 1 ? commandArgs[0] : null;
    if (suitePin is null || suitePin.Length != 64 || !suitePin.All(Uri.IsHexDigit))
        throw new InvalidOperationException("Expected the reviewed suite SHA-256 as the first argument.");

    string product = commandArgs.Length >= 2 ? commandArgs[1] : "ArchLucid";
    if (product is not ("ArchLucid" or "SecureNow"))
        throw new InvalidOperationException("Unsupported receipt product.");

    string revision = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(entry => entry.Key == "EngineRevision").Value ?? string.Empty;
    if (revision.Length != 40 || !revision.All(Uri.IsHexDigit))
        throw new InvalidOperationException("Build with -p:EngineRevision set to the exact source commit.");

    using Stream standardInput = Console.OpenStandardInput();
    byte[] buffer = new byte[MaxRequestBytes + 1];
    int read = standardInput.Read(buffer, 0, buffer.Length);
    if (read is <= 0 or > MaxRequestBytes)
        throw new InvalidOperationException("Input is empty or exceeds the byte limit.");

    using JsonDocument document = JsonDocument.Parse(buffer.AsMemory(0, read));
    JsonElement request = document.RootElement;
    Require(request.TryGetProperty("schemaVersion", out JsonElement schema) && schema.GetInt32() == 1, "schemaVersion");
    Require(request.TryGetProperty("scope", out JsonElement scope) && scope.GetString() == Scope, "scope");
    Require(request.TryGetProperty("product", out JsonElement productElement) && productElement.GetString() == product, "product");
    Require(request.TryGetProperty("releaseSha", out JsonElement releaseSha) && releaseSha.GetString() == revision, "releaseSha");
    Require(request.TryGetProperty("suiteSha256", out JsonElement suiteElement) && suiteElement.GetString() == suitePin, "suiteSha256");

    JsonElement receipt = Fnd140ProductReceiptEvaluator.EvaluateRequest(request, product);
    byte[] receiptCanonical = Fnd140CanonicalJson.CanonicalBytes(receipt);
    Console.OpenStandardOutput().Write(receiptCanonical);
    Environment.Exit(0);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    Environment.Exit(2);
}

static void Require(bool condition, string field)
{
    if (!condition)
        throw new InvalidOperationException($"Request does not match pinned {field}.");
}