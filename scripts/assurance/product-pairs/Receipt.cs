using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Receipt
{
    internal const string Scheme = "authoritative-source-v1";

    internal static async Task EmitAsync(string[] args, string product, string engineId, string contract,
        Func<JsonElement, string, Task<Partition>> analyze)
    {
        if (args.Length != 1 || args[0].Length != 64)
            throw new ArgumentException("Expected the verified adapter digest.");
        using MemoryStream input = new();
        await Console.OpenStandardInput().CopyToAsync(input);
        byte[] raw = input.ToArray();
        using JsonDocument document = JsonDocument.Parse(raw);
        JsonElement fixture = document.RootElement;
        if (fixture.GetProperty("product").GetString() != product
            || fixture.GetProperty("policy").GetProperty("contract").GetString() != contract
            || fixture.GetProperty("scope").GetProperty("mode").GetString() != "synthetic")
            throw new ArgumentException("Wrong product, policy, or scope for the offline adapter.");

        List<object> coverage = [];
        List<object> findings = [];
        string[] scopeKeys = fixture.GetProperty("scope").GetProperty("keys").EnumerateArray()
            .Select(item => item.GetString()!).ToArray();
        foreach (JsonElement partition in fixture.GetProperty("partitions").EnumerateArray())
        {
            string key = partition.GetProperty("scopeKey").GetString()!;
            if (partition.GetProperty("family").GetString() != engineId
                || partition.GetProperty("identityScheme").GetString() != Scheme || !scopeKeys.Contains(key))
                throw new ArgumentException("Partition is outside the registered engine scope.");
            Partition result = await analyze(fixture, key);
            coverage.Add(new { family = engineId, scopeKey = key, status = result.Status,
                reason = result.Reason, identityScheme = Scheme });
            findings.AddRange(result.Findings);
        }

        string revision = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(item => item.Key == "EngineRevision").Value!;
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            fixtureSha256 = Convert.ToHexStringLower(SHA256.HashData(raw)),
            engine = new { id = engineId, revision, model = (string?)null, promptVersion = (string?)null, adapterSha256 = args[0] },
            coverage,
            findings,
        }));
    }

    internal record Partition(string Status, string? Reason, IReadOnlyList<object> Findings);
}
