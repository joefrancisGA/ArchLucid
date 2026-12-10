using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd149;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Assurance;

[Trait("Suite", "Fnd149")]
public sealed class SystemicRootCausePortfolioCompareExportMapperTests
{
    private const string ReleaseSha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    [Fact]
    public void Map_carries_per_option_concentration_slices()
    {
        SystemicRootCausePortfolioCompareResponse compare = new()
        {
            SecondOrderBlocksRecommendation = true,
            AdvisoryGaps = ["second_order_per_option_contingency_simulated"],
            SecondOrderAdvisoryGaps = ["concentration_definite:dns-a:svc-1"],
            PerOptionConcentrationContingencySimulations =
            [
                new SystemicRootCausePortfolioOptionConcentrationContingencySimulation
                {
                    OptionId = "resource:fix-a",
                    MatchedContingencyDeltas =
                    [
                        new SystemicRootCausePortfolioConcentrationContingencyDelta
                        {
                            DefiniteNewCriticalOutages = ["svc-1"],
                        },
                    ],
                    EvidenceGaps = [],
                },
            ],
            PerOptionConcentrationGraphPreviews =
            [
                new SystemicRootCausePortfolioOptionConcentrationGraphPreview
                {
                    OptionId = "resource:fix-b",
                    ConcentrationAdvisoryGaps = ["concentration_completeness:bounded"],
                    EvidenceGaps = ["portfolio_option_concentration_subgraph_budget_exceeded"],
                },
            ],
        };

        SystemicRootCausePortfolioCompareOfflineExportDocument export =
            SystemicRootCausePortfolioCompareExportMapper.Map("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", ReleaseSha, compare);

        export.Scope.Should().Be(SystemicRootCausePortfolioCompareExportMapper.Scope);
        export.SchemaVersion.Should().Be(1);
        export.SecondOrderBlocksRecommendation.Should().BeTrue();
        export.PerOptionConcentrationContingencySimulations.Should().ContainSingle();
        export.PerOptionConcentrationGraphPreviews.Should().ContainSingle();

        using JsonDocument parsed = JsonDocument.Parse(SystemicRootCausePortfolioCompareExportMapper.CanonicalExportBytes(export));
        parsed.RootElement.GetProperty("scope").GetString().Should().Be(SystemicRootCausePortfolioCompareExportMapper.Scope);
        parsed.RootElement.GetProperty("perOptionConcentrationGraphPreviews").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public void Exported_document_passes_python_validate_export()
    {
        SystemicRootCausePortfolioCompareResponse compare = new()
        {
            SecondOrderBlocksRecommendation = true,
            AdvisoryGaps = ["second_order_per_option_contingency_simulated"],
            PerOptionConcentrationContingencySimulations =
            [
                new SystemicRootCausePortfolioOptionConcentrationContingencySimulation
                {
                    OptionId = "resource:fix-a",
                    MatchedContingencyDeltas =
                    [
                        new SystemicRootCausePortfolioConcentrationContingencyDelta
                        {
                            DefiniteNewCriticalOutages = ["svc-1"],
                        },
                    ],
                },
            ],
        };

        SystemicRootCausePortfolioCompareOfflineExportDocument export =
            SystemicRootCausePortfolioCompareExportMapper.Map("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", ReleaseSha, compare);

        byte[] canonical = SystemicRootCausePortfolioCompareExportMapper.CanonicalExportBytes(export);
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
                import validate_fnd149_portfolio_compare_export as suite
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

            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo)!;
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit(TimeSpan.FromSeconds(30));

            process.ExitCode.Should().Be(0, because: stderr);
            using JsonDocument report = JsonDocument.Parse(stdout);
            report.RootElement.GetProperty("status").GetString().Should().Be("pass");
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static string RepoRoot() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
}