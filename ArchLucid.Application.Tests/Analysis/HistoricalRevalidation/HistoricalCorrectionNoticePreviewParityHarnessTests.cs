using System.Text.Json;

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

/// <summary>FND-111: shared JSON oracle for C# preview_notice parity with Python mirror.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HistoricalCorrectionNoticePreviewParityHarnessTests
{
    [Fact]
    public void Json_oracle_matches_Preview_for_each_pinned_case()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            HistoricalCorrectionMateriality materiality = ParseEnum<HistoricalCorrectionMateriality>(
                caseRow.GetProperty("materiality").GetString()!);
            HistoricalCorrectionNoticeObligation obligation = ParseEnum<HistoricalCorrectionNoticeObligation>(
                caseRow.GetProperty("obligation").GetString()!);
            bool scopeVerified = caseRow.GetProperty("scopeVerified").GetBoolean();
            bool humanAdjudicationPending = caseRow.GetProperty("humanAdjudicationPending").GetBoolean();
            string expected = caseRow.GetProperty("expect").GetString()!;

            string actual = HistoricalCorrectionNoticePreview.Preview(
                materiality,
                obligation,
                scopeVerified,
                humanAdjudicationPending);

            Assert.True(
                string.Equals(expected, actual, StringComparison.Ordinal),
                $"Case '{id}' expected '{expected}' but got '{actual}'.");
        }
    }

    private static string FindFixture() =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "tests", "assurance", "fnd111", "notice-preview-parity-cases.json"));

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: false);
}