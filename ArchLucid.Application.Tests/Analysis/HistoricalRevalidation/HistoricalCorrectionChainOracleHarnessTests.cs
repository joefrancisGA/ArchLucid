using System.Text.Json;

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HistoricalCorrectionChainOracleHarnessTests
{
    [Fact]
    public void Json_chain_oracle_matches_assess_and_notice_preview_distinct()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            ProjectScopeKey scope = ProjectScopeKey.Create(
                Guid.Parse(caseRow.GetProperty("tenantId").GetString()!),
                Guid.Parse(caseRow.GetProperty("workspaceId").GetString()!),
                Guid.Parse(caseRow.GetProperty("projectId").GetString()!));
            bool hasComparableEvidenceCoverage = caseRow.GetProperty("hasComparableEvidenceCoverage").GetBoolean();
            bool scopeVerified = caseRow.GetProperty("scopeVerified").GetBoolean();
            HistoricalCorrectionNoticeObligation obligation = ParseEnum<HistoricalCorrectionNoticeObligation>(
                caseRow.GetProperty("obligation").GetString()!);
            HistoricalCorrectionMateriality expectedMateriality = ParseEnum<HistoricalCorrectionMateriality>(
                caseRow.GetProperty("expectMateriality").GetString()!);
            bool expectedPending = caseRow.GetProperty("expectHumanAdjudicationPending").GetBoolean();
            string expectedNotice = caseRow.GetProperty("expectNotice").GetString()!;
            string expectedDistinct = caseRow.GetProperty("expectPreviewDistinctBucket").GetString()!;

            IReadOnlyList<HistoricalFindingComparisonReport.Observation> original =
                HistoricalCorrectionMaterialityAssessmentOracleHarnessTests.BuildObservationsFromJson(
                    caseRow.GetProperty("original"));
            IReadOnlyList<HistoricalFindingComparisonReport.Observation> corrected =
                HistoricalCorrectionMaterialityAssessmentOracleHarnessTests.BuildObservationsFromJson(
                    caseRow.GetProperty("corrected"));

            HistoricalCorrectionMaterialityAssessment.Result assessment =
                HistoricalCorrectionMaterialityAssessment.Assess(
                    scope,
                    original,
                    corrected,
                    hasComparableEvidenceCoverage,
                    obligation,
                    scopeVerified);

            Assert.Equal(expectedMateriality, assessment.Materiality);
            Assert.Equal(expectedPending, assessment.HumanAdjudicationPending);
            Assert.Equal(expectedNotice, assessment.NoticePreviewRecommendation);

            if (scopeVerified)
            {
                IReadOnlyDictionary<string, string> distinct = HistoricalCorrectionNoticePreview.PreviewDistinct([
                    new HistoricalCorrectionNoticePreview.ReviewedCorrection(
                        scope,
                        "campaign-correction-oracle",
                        assessment.Materiality,
                        obligation,
                        ScopeVerified: true,
                        assessment.HumanAdjudicationPending),
                ]);

                Assert.Equal(expectedDistinct, Assert.Single(distinct.Values));
            }
            else
            {
                Assert.Equal(
                    expectedNotice,
                    HistoricalCorrectionNoticePreview.Preview(
                        assessment.Materiality,
                        obligation,
                        scopeVerified: false,
                        assessment.HumanAdjudicationPending));
            }
        }
    }

    private static string FindFixture() =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "tests", "assurance", "fnd109_110_111", "correction-chain-oracle-cases.json"));

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: false);
}