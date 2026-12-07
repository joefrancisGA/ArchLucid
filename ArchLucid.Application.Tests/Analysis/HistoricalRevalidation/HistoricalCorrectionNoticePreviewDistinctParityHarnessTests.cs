using System.Text.Json;

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HistoricalCorrectionNoticePreviewDistinctParityHarnessTests
{
    [Fact]
    public void Json_oracle_matches_PreviewDistinct_for_each_pinned_case()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            Guid tenantId = Guid.Parse(caseRow.GetProperty("tenantId").GetString()!);
            Guid workspaceId = Guid.Parse(caseRow.GetProperty("workspaceId").GetString()!);
            Guid projectId = Guid.Parse(caseRow.GetProperty("projectId").GetString()!);
            string correctionId = caseRow.GetProperty("correctionId").GetString()!;
            string expected = caseRow.GetProperty("expect").GetString()!;
            ProjectScopeKey scope = ProjectScopeKey.Create(tenantId, workspaceId, projectId);
            List<HistoricalCorrectionNoticePreview.ReviewedCorrection> corrections = [];

            foreach (JsonElement row in caseRow.GetProperty("corrections").EnumerateArray())
            {
                HistoricalCorrectionMateriality materiality = ParseEnum<HistoricalCorrectionMateriality>(
                    row.GetProperty("materiality").GetString()!);
                HistoricalCorrectionNoticeObligation obligation = ParseEnum<HistoricalCorrectionNoticeObligation>(
                    row.GetProperty("obligation").GetString()!);
                bool scopeVerified = row.GetProperty("scopeVerified").GetBoolean();
                bool humanAdjudicationPending = row.GetProperty("humanAdjudicationPending").GetBoolean();

                corrections.Add(new HistoricalCorrectionNoticePreview.ReviewedCorrection(
                    scope,
                    correctionId,
                    materiality,
                    obligation,
                    scopeVerified,
                    humanAdjudicationPending));
            }

            IReadOnlyDictionary<string, string> distinct =
                HistoricalCorrectionNoticePreview.PreviewDistinct(corrections);

            string key =
                $"{tenantId:D}|{workspaceId:D}|{projectId:D}|{correctionId.Trim()}";

            Assert.True(distinct.TryGetValue(key, out string? actual), $"Case '{id}' missing key '{key}'.");
            Assert.Equal(expected, actual);
        }
    }

    private static string FindFixture() =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "tests", "assurance", "fnd111", "notice-preview-distinct-parity-cases.json"));

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: false);
}