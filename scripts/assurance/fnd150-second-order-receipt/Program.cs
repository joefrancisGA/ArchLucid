using System.Reflection;
using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd150;

const string Scope = SecondOrderRiskSyntheticReceiptEvaluator.Scope;
const int MaxRequestBytes = 8 * 1024 * 1024;

try
{
    string[] commandArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
    string? suitePin = commandArgs.Length >= 1 ? commandArgs[0] : null;

    if (suitePin is null || suitePin.Length != 64 || !suitePin.All(Uri.IsHexDigit))
    {
        throw new InvalidOperationException("Expected the reviewed suite SHA-256 as the first argument.");
    }

    string product = commandArgs.Length >= 2 ? commandArgs[1] : "ArchLucid";
    string mode = commandArgs.Length >= 3 ? commandArgs[2] : "incremental";

    if (product is not ("ArchLucid" or "SecureNow"))
    {
        throw new InvalidOperationException("Unsupported receipt product.");
    }

    if (mode is not ("full" or "incremental"))
    {
        throw new InvalidOperationException("Unsupported receipt mode.");
    }

    string revision = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(entry => entry.Key == "EngineRevision").Value ?? string.Empty;

    if (revision.Length != 40 || !revision.All(Uri.IsHexDigit))
    {
        throw new InvalidOperationException("Build with -p:EngineRevision set to the exact source commit.");
    }

    using Stream standardInput = Console.OpenStandardInput();
    using MemoryStream payload = new();
    byte[] chunk = new byte[16 * 1024];
    int bytesRead;

    while ((bytesRead = standardInput.Read(chunk, 0, chunk.Length)) > 0)
    {
        if (payload.Length + bytesRead > MaxRequestBytes)
        {
            throw new InvalidOperationException("Input is empty or exceeds the byte limit.");
        }

        payload.Write(chunk, 0, bytesRead);
    }

    if (payload.Length <= 0)
    {
        throw new InvalidOperationException("Input is empty or exceeds the byte limit.");
    }

    using JsonDocument document = JsonDocument.Parse(payload.ToArray());
    JsonElement request = document.RootElement;
    Require(request.TryGetProperty("schemaVersion", out JsonElement schema) && schema.GetInt32() == 1, "schemaVersion");
    Require(request.TryGetProperty("scope", out JsonElement scope) && scope.GetString() == Scope, "scope");
    Require(request.TryGetProperty("product", out JsonElement productElement) && productElement.GetString() == product, "product");
    Require(request.TryGetProperty("mode", out JsonElement modeElement) && modeElement.GetString() == mode, "mode");
    Require(request.TryGetProperty("releaseSha", out JsonElement releaseSha) && releaseSha.GetString() == revision, "releaseSha");
    Require(request.TryGetProperty("suiteSha256", out JsonElement suiteElement) && suiteElement.GetString() == suitePin, "suiteSha256");

    JsonElement receipt = SecondOrderRiskSyntheticReceiptEvaluator.EvaluateRequest(request, product, mode);
    byte[] receiptCanonical = Fnd150CanonicalJson.CanonicalBytes(receipt);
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
    {
        throw new InvalidOperationException($"Request does not match pinned {field}.");
    }
}