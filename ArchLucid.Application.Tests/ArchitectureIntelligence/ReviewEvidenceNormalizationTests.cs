using System.Globalization;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ReviewEvidenceNormalizationTests
{
    [Theory]
    [InlineData("en-US", "monthly budget $125.50", 12550)]
    [InlineData("de-DE", "monthly budget $125.50", 12550)]
    [InlineData("fr-FR", "monthly budget $125.50", 12550)]
    [InlineData("de-DE", "monthly budget $125", 12500)]
    public void MonthlyUsdCeilingUsesTheSameDecimalSyntaxAcrossCultures(
        string cultureName,
        string constraint,
        int expectedCents)
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            Assert.Equal(expectedCents / 100m, SpecialistReviewModelAdequacy.TryParseMonthlyCostCeilingUsd(constraint));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData("High", ReviewConclusion.Fail, true)]
    [InlineData("  hiGh  ", ReviewConclusion.Fail, true)]
    [InlineData("\tCRITICAL ", ReviewConclusion.Fail, true)]
    [InlineData("  Critical  ", ReviewConclusion.Pass, false)]
    [InlineData("Medium", ReviewConclusion.Fail, false)]
    [InlineData("   ", ReviewConclusion.Fail, false)]
    public void SelectiveAdversarialRecheckUsesCanonicalSeverity(
        string severity,
        ReviewConclusion conclusion,
        bool expected)
    {
        SpecialistReviewFinding finding = new()
        {
            Severity = severity,
            Conclusion = conclusion,
        };

        Assert.Equal(expected, SelectiveHighSeverityAdversarialPolicy.RequiresRecheck(finding));
    }
}
