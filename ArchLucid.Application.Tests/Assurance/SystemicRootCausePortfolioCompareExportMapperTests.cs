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
}