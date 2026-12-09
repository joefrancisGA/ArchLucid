using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ArchLucid.Application.Assurance.Fnd145;

namespace ArchLucid.Application.Tests.Assurance;

[Trait("Suite", "Fnd145")]
public sealed class SystemicRemediationSyntheticReceiptEvaluatorTests
{
    private const string SuitePin = "5f5bdf50f2ccb5af72b5a6b2dedd807c1e9ffc1a0b073e342efcb8e9e854d9fc";
    private const string ReleaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public void SharedRollout_matches_python_project_candidate_plan_and_attribution()
    {
        JsonElement request = BuildHarnessRequest("ArchLucid");
        JsonElement receipt = SystemicRemediationSyntheticReceiptEvaluator.EvaluateRequest(request, "ArchLucid");
        JsonElement world = FindWorld(receipt, "shared-rollout");

        Dictionary<string, string> attribution = world.GetProperty("attribution").EnumerateObject()
            .ToDictionary(row => row.Name, row => row.Value.GetString()!, StringComparer.Ordinal);

        Assert.Equal("module.shared", attribution["alpha"]);
        Assert.Equal("module.shared", attribution["beta"]);
        Assert.Equal("none", attribution["safe"]);

        JsonElement plan = world.GetProperty("plan");
        Assert.Equal(JsonSerializer.Serialize(new[] { "module-fix" }), plan.GetProperty("selected").GetRawText());
        Assert.Equal(10, plan.GetProperty("benefit").GetInt32());
    }

    [Fact]
    public void Worlds_match_python_project_candidate_arch_lucid()
    {
        JsonElement request = RunPythonRequest("ArchLucid");
        JsonElement csharp = SystemicRemediationSyntheticReceiptEvaluator.EvaluateRequest(request, "ArchLucid");
        JsonElement python = RunPythonProjectCandidate(request);

        Assert.True(
            JsonNode.DeepEquals(JsonNode.Parse(python.GetProperty("worlds").GetRawText()), JsonNode.Parse(csharp.GetProperty("worlds").GetRawText())),
            "C# worlds differ from Python project_candidate.");
    }

    [Fact]
    public void Both_products_emit_same_world_bodies_except_header_product()
    {
        JsonElement archLucid = SystemicRemediationSyntheticReceiptEvaluator.EvaluateRequest(BuildHarnessRequest("ArchLucid"), "ArchLucid");
        JsonElement secureNow = SystemicRemediationSyntheticReceiptEvaluator.EvaluateRequest(BuildHarnessRequest("SecureNow"), "SecureNow");

        Assert.Equal(
            archLucid.GetProperty("worlds").GetRawText(),
            secureNow.GetProperty("worlds").GetRawText());
    }

    private static JsonElement RunPythonRequest(string product)
    {
        string repoRoot = RepoRoot();
        string script = Path.Combine(repoRoot, "scripts", "assurance", "evaluate_systemic_remediation.py");
        string suite = Path.Combine(repoRoot, "tests", "assurance", "fnd145", "systemic-worlds.json");

        ProcessStartInfo startInfo = new()
        {
            FileName = "python3",
            Arguments = $"\"{script}\" --suite \"{suite}\" --suite-sha256 {SuitePin} --release-sha {ReleaseSha} request --product {product}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start python3.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.True(process.ExitCode == 0, stderr);

        using JsonDocument document = JsonDocument.Parse(stdout);
        return document.RootElement.Clone();
    }

    private static JsonElement RunPythonProjectCandidate(JsonElement request)
    {
        string repoRoot = RepoRoot();
        string tempRequest = Path.GetTempFileName();

        try
        {
            File.WriteAllText(tempRequest, request.GetRawText());

            string inline = """
                import json, sys
                from pathlib import Path
                ROOT = Path(sys.argv[1])
                sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
                sys.path.insert(0, str(ROOT / "scripts" / "ci" / "tests"))
                from test_evaluate_systemic_remediation import project_candidate
                req = json.load(open(sys.argv[2]))
                print(json.dumps(project_candidate(req), separators=(',', ':')))
                """;

            string inlinePath = Path.GetTempFileName() + ".py";
            File.WriteAllText(inlinePath, inline);

            ProcessStartInfo startInfo = new()
            {
                FileName = "python3",
                Arguments = $"\"{inlinePath}\" \"{repoRoot}\" \"{tempRequest}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start python3.");
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            Assert.True(process.ExitCode == 0, stderr);

            using JsonDocument document = JsonDocument.Parse(stdout);
            return document.RootElement.Clone();
        }
        finally
        {
            File.Delete(tempRequest);
        }
    }

    private static JsonElement BuildHarnessRequest(string product)
    {
        string suitePath = Path.Combine(
            RepoRoot(),
            "tests",
            "assurance",
            "fnd145",
            "systemic-worlds.json");

        using JsonDocument suite = JsonDocument.Parse(File.ReadAllText(suitePath));
        List<object> worlds = [];

        foreach (JsonElement world in suite.RootElement.GetProperty("worlds").EnumerateArray())
        {
            List<object> checkpoints = [];

            foreach (JsonElement frame in world.GetProperty("checkpoints").EnumerateArray())
            {
                Dictionary<string, object?> checkpoint = new(StringComparer.Ordinal)
                {
                    ["at"] = frame.GetProperty("at").GetInt32(),
                    ["corrected"] = JsonSerializer.Deserialize<object>(frame.GetProperty("corrected").GetRawText())!,
                    ["approved"] = JsonSerializer.Deserialize<object>(frame.GetProperty("approved").GetRawText())!,
                    ["observations"] = JsonSerializer.Deserialize<object>(frame.GetProperty("observations").GetRawText())!,
                };

                checkpoints.Add(checkpoint);
            }

            worlds.Add(new Dictionary<string, object?>
            {
                ["id"] = world.GetProperty("id").GetString(),
                ["scope"] = world.GetProperty("scope").GetString(),
                ["modules"] = JsonSerializer.Deserialize<object>(world.GetProperty("modules").GetRawText())!,
                ["instances"] = JsonSerializer.Deserialize<object>(world.GetProperty("instances").GetRawText())!,
                ["actions"] = JsonSerializer.Deserialize<object>(world.GetProperty("actions").GetRawText())!,
                ["limits"] = JsonSerializer.Deserialize<object>(world.GetProperty("limits").GetRawText())!,
                ["checkpoints"] = checkpoints,
            });
        }

        Dictionary<string, object?> request = new(StringComparer.Ordinal)
        {
            ["schemaVersion"] = 1,
            ["scope"] = SystemicRemediationSyntheticReceiptEvaluator.Scope,
            ["suiteSha256"] = SuitePin,
            ["releaseSha"] = ReleaseSha,
            ["product"] = product,
            ["worlds"] = worlds,
        };

        return JsonSerializer.SerializeToElement(request);
    }

    private static JsonElement FindWorld(JsonElement receipt, string worldId)
    {
        foreach (JsonElement world in receipt.GetProperty("worlds").EnumerateArray())
        {
            if (world.GetProperty("worldId").GetString() == worldId)
            {
                return world;
            }
        }

        throw new InvalidOperationException($"World {worldId} not found.");
    }

    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArchLucid.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}