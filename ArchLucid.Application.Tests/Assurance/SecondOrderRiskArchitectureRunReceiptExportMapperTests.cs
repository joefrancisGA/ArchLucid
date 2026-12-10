using System.Text.Json;
using ArchLucid.Application.Assurance.Fnd150;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Assurance;

[Trait("Suite", "Fnd147")]
public sealed class SecondOrderRiskArchitectureRunReceiptExportMapperTests
{
    private const string ReleaseSha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    [Fact]
    public void Map_blocks_when_receipt_blocks_recommendation()
    {
        SecondOrderRiskAssuranceReceiptResponse receipt = new()
        {
            Product = "ArchLucid",
            RunId = Guid.NewGuid().ToString("D"),
            SecondOrderBlocksRecommendation = true,
            SecondOrderAdvisoryGaps = ["shared_failure_domain:primary+standby"],
        };

        SecondOrderRiskArchitectureRunReceiptExportDocument export =
            SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, ReleaseSha);

        export.OfflineHarnessParity.MappedPredictionGate.Should().Be("block");
        export.OfflineHarnessParity.DeltaIntroduced.Should().Contain("shared/primary+standby");
    }

    [Fact]
    public void Exported_document_passes_python_validate_export()
    {
        SecondOrderRiskAssuranceReceiptResponse receipt = new()
        {
            Product = "SecureNow",
            RunId = Guid.NewGuid().ToString("D"),
            SecondOrderAdvisoryGaps =
            [
                "concentration_definite:dns-a:svc-1",
                "privilege_concentration:resource:cccccccc-cccc-cccc-cccc-cccccccccccc",
                "attack_path_counterfactual:removed:aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            ],
            EvidenceGaps = ["synthetic_second_order_worlds_not_emulated"],
        };

        SecondOrderRiskArchitectureRunReceiptExportDocument export =
            SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, ReleaseSha);

        byte[] canonical = SecondOrderRiskArchitectureRunReceiptExportMapper.CanonicalExportBytes(export);
        string tempPath = Path.GetTempFileName();

        try
        {
            File.WriteAllBytes(tempPath, canonical);
            string inlinePath = Path.GetTempFileName() + ".py";
            string inline = """
                import json, sys
                from pathlib import Path
                ROOT = Path(sys.argv[1])
                sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
                import evaluate_second_order_risk as suite
                document = json.loads(Path(sys.argv[2]).read_text(encoding="utf-8"))
                print(json.dumps(suite.validate_export(document, sys.argv[3]), separators=(",", ":")))
                """;

            File.WriteAllText(inlinePath, inline);

            System.Diagnostics.ProcessStartInfo startInfo = new()
            {
                FileName = "python3",
                Arguments = $"\"{inlinePath}\" \"{RepoRoot()}\" \"{tempPath}\" {ReleaseSha}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start python3.");

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            process.ExitCode.Should().Be(0, stderr);
            using JsonDocument document = JsonDocument.Parse(stdout);
            document.RootElement.GetProperty("status").GetString().Should().Be("pass");
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;

        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "ArchLucid.sln")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}