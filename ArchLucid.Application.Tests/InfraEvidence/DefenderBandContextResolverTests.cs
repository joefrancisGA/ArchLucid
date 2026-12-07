using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class DefenderBandContextResolverTests
{
    [Fact]
    public void BuildHopPosture_only_lists_controls_with_a_score_gap()
    {
        AzureInventoryDefenderBandContextReadModel context = new()
        {
            DefenderScoreControls =
            [
                new AzureInventoryDefenderScoreControlReadModel { ControlName = "Complete", CurrentScore = 10, MaxScore = 10 },
                new AzureInventoryDefenderScoreControlReadModel { ControlName = "SmallerGap", CurrentScore = 8, MaxScore = 10 },
                new AzureInventoryDefenderScoreControlReadModel { ControlName = "LargerGap", CurrentScore = 2, MaxScore = 10 },
                new AzureInventoryDefenderScoreControlReadModel { ControlName = "NotScored" },
            ],
        };

        DefenderHopPostureEvidence posture =
            DefenderBandContextResolver.BuildHopPosture(context, DefenderSecureScoreOrdinalBand.Low);

        posture.WeakControlNames.Should().Equal("LargerGap", "SmallerGap");
    }

    [Theory]
    [InlineData(false, "parent-path High; path High")]
    [InlineData(true, "path High; parent-path High")]
    public void BuildHopPosture_deduplicates_only_exact_citations_per_resource(bool shortFirst, string expected)
    {
        Guid firstId = Guid.NewGuid();
        Guid secondId = Guid.NewGuid();
        const string firstArmId = "/subscriptions/demo/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/first";
        const string secondArmId = "/subscriptions/demo/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/second";
        AzureInventoryDefenderAttackPathReadModel longPath = new()
        {
            AttackPathId = "parent-path",
            RiskLevel = "High",
            EntryResourceIds = firstArmId,
            TargetResourceIds = firstArmId,
        };
        AzureInventoryDefenderAttackPathReadModel shortPath = new()
        {
            AttackPathId = "path",
            RiskLevel = "High",
            EntryResourceIds = firstArmId,
            TargetResourceIds = secondArmId,
        };
        AzureInventoryDefenderBandContextReadModel context = new()
        {
            Resources =
            [
                new AzureInventoryDefenderResourceRefReadModel { CloudResourceId = firstId, AzureResourceId = firstArmId },
                new AzureInventoryDefenderResourceRefReadModel { CloudResourceId = secondId, AzureResourceId = secondArmId },
            ],
            DefenderAttackPaths = shortFirst ? [shortPath, longPath, shortPath] : [longPath, shortPath, shortPath],
        };

        DefenderHopPostureEvidence result =
            DefenderBandContextResolver.BuildHopPosture(context, DefenderSecureScoreOrdinalBand.High);

        Assert.Equal(expected, result.AttackPathCitationByCloudResourceId[firstId]);
        Assert.Equal("path High", result.AttackPathCitationByCloudResourceId[secondId]);
    }
}
