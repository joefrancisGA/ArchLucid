using System.Text.Json;

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HistoricalCorrectionMaterialityAssessmentOracleHarnessTests
{
    [Fact]
    public void Json_oracle_matches_Assess_for_each_pinned_campaign_row()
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

            IReadOnlyList<HistoricalFindingComparisonReport.Observation> original =
                BuildObservations(caseRow.GetProperty("original"));
            IReadOnlyList<HistoricalFindingComparisonReport.Observation> corrected =
                BuildObservations(caseRow.GetProperty("corrected"));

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
            Assert.False(string.IsNullOrWhiteSpace(assessment.CriteriaVersion), $"Case '{id}' criteria version required.");
        }
    }

    internal static List<HistoricalFindingComparisonReport.Observation> BuildObservationsFromJson(JsonElement rows) =>
        BuildObservations(rows);

    private static List<HistoricalFindingComparisonReport.Observation> BuildObservations(JsonElement rows)
    {
        List<HistoricalFindingComparisonReport.Observation> observations = [];

        foreach (JsonElement row in rows.EnumerateArray())
        {
            string findingId = row.GetProperty("findingId").GetString()!;
            FindingSeverity severity = ParseEnum<FindingSeverity>(row.GetProperty("severity").GetString()!);
            Finding finding = NewFinding(findingId, severity);
            observations.Add(new HistoricalFindingComparisonReport.Observation(finding, "decision-1"));
        }

        return observations;
    }

    private static Finding NewFinding(string findingId, FindingSeverity severity) => new()
    {
        FindingId = findingId,
        FindingType = "access-boundary",
        Title = $"Finding {findingId}",
        Severity = severity,
        Rationale = "Oracle fixture rationale.",
        EvidenceRefs = ["inventory:acl"],
        RecommendedActions = ["Review"],
    };

    private static string FindFixture() =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "tests", "assurance", "fnd109", "materiality-assessment-oracle-cases.json"));

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: false);
}