using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd156StatefulAuthorizationPipelineReceiptTests
{
    private const string ReleaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string SuitePin = "902e2bab25b5d534c9e1defd8169337af9a879dec2253d37d0684c6cd6f6da51";

    private static readonly string FixturePath = Path.Combine(
        FindRepoRoot(),
        "tests",
        "assurance",
        "fnd156",
        "symbolic-worlds.json");

    [Fact]
    public void Produce_every_fixture_frame_matches_expected_blocks()
    {
        (JsonElement root, _) = LoadSuite();

        Fnd156StatefulAuthorizationPipelineReceipt receipt = Fnd156StatefulAuthorizationPipeline.Produce(
            root,
            SuitePin,
            ReleaseSha,
            product: "ArchLucid",
            mode: "full");

        foreach (JsonElement world in root.GetProperty("worlds").EnumerateArray())
        {
            string worldId = world.GetProperty("id").GetString() ?? string.Empty;
            Fnd156StatefulAuthorizationWorldReceipt worldReceipt =
                receipt.Worlds.Single(row => row.WorldId == worldId);

            foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
            {
                string frameId = frame.GetProperty("id").GetString() ?? string.Empty;
                JsonElement expected = frame.GetProperty("expected");
                Fnd156StatefulAuthorizationFrameReceipt actual =
                    worldReceipt.Frames.Single(row => row.Id == frameId);

                AssertFrameMatchesExpected(actual, expected);
            }
        }
    }

    [Fact]
    public void Produce_full_and_incremental_agree_for_both_products()
    {
        (JsonElement root, _) = LoadSuite();
        List<Fnd156StatefulAuthorizationPipelineReceipt> receipts = [];

        foreach (string product in new[] { "ArchLucid", "SecureNow" })
        {
            Fnd156StatefulAuthorizationPipelineReceipt full = Fnd156StatefulAuthorizationPipeline.Produce(
                root, SuitePin, ReleaseSha, product, "full");
            Fnd156StatefulAuthorizationPipelineReceipt incremental = Fnd156StatefulAuthorizationPipeline.Produce(
                root, SuitePin, ReleaseSha, product, "incremental");

            AssertReceiptFramesMatch(full, incremental);
            receipts.Add(full);
            receipts.Add(incremental);
        }

        string compareResult = RunPythonCompare(receipts);
        using JsonDocument document = JsonDocument.Parse(compareResult);
        JsonElement rootElement = document.RootElement;

        rootElement.GetProperty("status").GetString().Should().Be("pass");
        rootElement.GetProperty("promotionAuthorized").GetBoolean().Should().BeFalse();
        rootElement.GetProperty("missingRuns").EnumerateArray().Should().BeEmpty();
    }

    private static void AssertReceiptFramesMatch(
        Fnd156StatefulAuthorizationPipelineReceipt left,
        Fnd156StatefulAuthorizationPipelineReceipt right)
    {
        left.Worlds.Select(world => world.WorldId).Should().Equal(right.Worlds.Select(world => world.WorldId));

        foreach (string worldId in left.Worlds.Select(world => world.WorldId))
        {
            List<Fnd156StatefulAuthorizationFrameReceipt> leftFrames =
                left.Worlds.Single(world => world.WorldId == worldId).Frames;
            List<Fnd156StatefulAuthorizationFrameReceipt> rightFrames =
                right.Worlds.Single(world => world.WorldId == worldId).Frames;

            leftFrames.Select(frame => frame.Id).Should().Equal(rightFrames.Select(frame => frame.Id));

            for (int index = 0; index < leftFrames.Count; index++)
            {
                Fnd156StatefulAuthorizationFrameReceipt leftFrame = leftFrames[index];
                Fnd156StatefulAuthorizationFrameReceipt rightFrame = rightFrames[index];

                leftFrame.Status.Should().Be(rightFrame.Status);
                leftFrame.Reason.Should().Be(rightFrame.Reason);
                leftFrame.Gate.Should().Be(rightFrame.Gate);
                leftFrame.Witness.Should().HaveCount(rightFrame.Witness.Count);

                for (int witnessIndex = 0; witnessIndex < leftFrame.Witness.Count; witnessIndex++)
                {
                    Fnd156StatefulAuthorizationWitnessState leftWitness = leftFrame.Witness[witnessIndex];
                    Fnd156StatefulAuthorizationWitnessState rightWitness = rightFrame.Witness[witnessIndex];

                    leftWitness.Via.Should().Be(rightWitness.Via);
                    leftWitness.Node.Should().Be(rightWitness.Node);
                    leftWitness.Principal.Should().Be(rightWitness.Principal);
                    leftWitness.Tick.Should().Be(rightWitness.Tick);
                    leftWitness.PermitUntil.Should().Be(rightWitness.PermitUntil);
                }
            }
        }
    }

    private static void AssertFrameMatchesExpected(
        Fnd156StatefulAuthorizationFrameReceipt actual,
        JsonElement expected)
    {
        actual.Status.Should().Be(expected.GetProperty("status").GetString());
        actual.Reason.Should().Be(expected.GetProperty("reason").GetString());
        actual.Gate.Should().Be(expected.GetProperty("gate").GetString());

        if (expected.GetProperty("status").GetString() == "feasible")
        {
            actual.Witness.Should().NotBeEmpty();
            JsonElement witness = expected.GetProperty("witness");
            actual.Witness.Should().HaveCount(witness.GetArrayLength());

            for (int index = 0; index < witness.GetArrayLength(); index++)
            {
                JsonElement want = witness[index];
                Fnd156StatefulAuthorizationWitnessState have = actual.Witness[index];

                have.Via.Should().Be(want.GetProperty("via").ValueKind == JsonValueKind.Null
                    ? null
                    : want.GetProperty("via").GetString());
                have.Node.Should().Be(want.GetProperty("node").GetString());
                have.Principal.Should().Be(want.GetProperty("principal").GetString());
                have.Tick.Should().Be(want.GetProperty("tick").GetInt32());
                have.PermitUntil.Should().Be(want.GetProperty("permitUntil").GetInt32());
            }
        }
        else
        {
            actual.Witness.Should().BeEmpty();
        }
    }

    private static string RunPythonCompare(IReadOnlyList<Fnd156StatefulAuthorizationPipelineReceipt> receipts)
    {
        string tempDirectory = Path.Combine(Path.GetTempPath(), "fnd156-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            string repoRoot = FindRepoRoot();
            List<string> compareReceiptArguments = [];

            foreach (Fnd156StatefulAuthorizationPipelineReceipt receipt in receipts)
            {
                string fileName = $"{receipt.Product}-{receipt.Mode}.json";
                string filePath = Path.Combine(tempDirectory, fileName);
                string json = Fnd156StatefulAuthorizationPipeline.SerializeReceipt(receipt);
                File.WriteAllText(filePath, json);

                string digest = ComputePythonReceiptDigest(filePath, repoRoot);
                compareReceiptArguments.Add($"--receipt \"{filePath}\" {digest}");
            }

            string compareArgs = string.Join(' ', compareReceiptArguments);
            string command =
                $"python3 \"{Path.Combine(repoRoot, "scripts/assurance/evaluate_stateful_path_feasibility.py")}\" " +
                $"--suite \"{FixturePath}\" --suite-sha256 {SuitePin} --release-sha {ReleaseSha} compare {compareArgs}";

            ProcessStartInfo startInfo = new()
            {
                FileName = "/bin/bash",
                ArgumentList = { "-lc", command },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = repoRoot,
            };

            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start python compare.");

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Python compare failed ({process.ExitCode}).\nstdout:\n{stdout}\nstderr:\n{stderr}");
            }

            return stdout;
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

    private static string ComputePythonReceiptDigest(string filePath, string repoRoot)
    {
        string script =
            "import json,sys;" +
            "from pathlib import Path;" +
            "sys.path.insert(0,'scripts/assurance');" +
            "import verify_incremental_equivalence as rules;" +
            "data=json.loads(Path(sys.argv[1]).read_text());" +
            "print(rules.digest(data))";

        ProcessStartInfo startInfo = new()
        {
            FileName = "python3",
            ArgumentList = { "-c", script, filePath },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = repoRoot,
        };

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start python digest helper.");

        string stdout = process.StandardOutput.ReadToEnd().Trim();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Python receipt digest failed.\nstdout:\n{stdout}\nstderr:\n{stderr}");
        }

        return stdout;
    }

    private static (JsonElement Root, string SuiteSha256) LoadSuite()
    {
        byte[] bytes = File.ReadAllBytes(FixturePath);
        string suiteSha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        JsonDocument document = JsonDocument.Parse(bytes);

        return (document.RootElement.Clone(), suiteSha256);
    }

    private static string FindRepoRoot()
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