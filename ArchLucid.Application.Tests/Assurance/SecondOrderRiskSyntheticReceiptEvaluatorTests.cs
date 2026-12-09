using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ArchLucid.Application.Assurance.Fnd150;

namespace ArchLucid.Application.Tests.Assurance;

[Trait("Suite", "Fnd150")]
public sealed class SecondOrderRiskSyntheticReceiptEvaluatorTests
{
    private const string SuitePin = "7babe597a100a5e813633ebce9d2d8363425ef598691847e12d60434b9f1232c";
    private const string ReleaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public void Incremental_shared_identity_proposed_frame_blocks_on_common_failure()
    {
        JsonElement request = RunPythonRequest("SecureNow", "incremental");
        JsonElement receipt = SecondOrderRiskSyntheticReceiptEvaluator.EvaluateRequest(request, "SecureNow", "incremental");
        JsonElement frame = FindFrame(receipt, "shared-identity", "proposed");

        Assert.Equal("block", frame.GetProperty("predictionGate").GetString());
        Assert.Contains("shared/loss-shared", frame.GetProperty("delta").GetProperty("introduced").EnumerateArray()
            .Select(row => row.GetString()));
    }

    [Fact]
    public void Full_and_incremental_modes_produce_identical_worlds_for_ArchLucid()
    {
        JsonElement fullRequest = RunPythonRequest("ArchLucid", "full");
        JsonElement incrementalRequest = RunPythonRequest("ArchLucid", "incremental");

        JsonElement full = SecondOrderRiskSyntheticReceiptEvaluator.EvaluateRequest(fullRequest, "ArchLucid", "full");
        JsonElement incremental = SecondOrderRiskSyntheticReceiptEvaluator.EvaluateRequest(incrementalRequest, "ArchLucid", "incremental");

        Assert.Equal(full.GetProperty("worlds").GetRawText(), incremental.GetProperty("worlds").GetRawText());
    }

    [Fact]
    public void Worlds_match_python_candidate_incremental_secure_now()
    {
        JsonElement request = RunPythonRequest("SecureNow", "incremental");
        JsonElement csharp = SecondOrderRiskSyntheticReceiptEvaluator.EvaluateRequest(request, "SecureNow", "incremental");
        JsonElement python = RunPythonCandidate(request);

        Assert.True(
            JsonNode.DeepEquals(JsonNode.Parse(python.GetProperty("worlds").GetRawText()), JsonNode.Parse(csharp.GetProperty("worlds").GetRawText())),
            "C# worlds differ from Python candidate.");
    }

    private static JsonElement RunPythonRequest(string product, string mode)
    {
        string repoRoot = RepoRoot();
        string script = Path.Combine(repoRoot, "scripts", "assurance", "evaluate_second_order_risk.py");
        string suite = Path.Combine(repoRoot, "tests", "assurance", "fnd150", "second-order-worlds.json");

        ProcessStartInfo startInfo = new()
        {
            FileName = "python3",
            Arguments = $"\"{script}\" --suite \"{suite}\" --suite-sha256 {SuitePin} --release-sha {ReleaseSha} request --product {product} --mode {mode}",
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

    private static JsonElement RunPythonCandidate(JsonElement request)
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
                from test_evaluate_second_order_risk import candidate
                req = json.load(open(sys.argv[2]))
                print(json.dumps(candidate(req)[0], separators=(',', ':')))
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

    private static JsonElement FindFrame(JsonElement receipt, string worldId, string frameId)
    {
        foreach (JsonElement world in receipt.GetProperty("worlds").EnumerateArray())
        {
            if (world.GetProperty("worldId").GetString() != worldId)
            {
                continue;
            }

            foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
            {
                if (frame.GetProperty("id").GetString() == frameId)
                {
                    return frame;
                }
            }
        }

        throw new InvalidOperationException($"Frame {worldId}/{frameId} not found.");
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