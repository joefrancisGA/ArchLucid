using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CrossReviewFindingCorrelationServiceTests
{
    private readonly CrossReviewFindingCorrelationService _sut = new();

    [SkippableFact]
    public void Correlate_usesPolicyRuleFingerprint_whenBothSidesExposePolicyRule()
    {
        ArchitectureFinding left = Finding("left-1", "rule-a", "Security", "Public storage");
        ArchitectureFinding right = Finding("right-1", "rule-a", "Security", "Public storage");

        CrossReviewFindingCorrelationResult result = _sut.Correlate([left], [right]);

        result.MatchedPairs.Should().ContainSingle();
        result.MatchedPairs[0].Method.Should().Be(FindingCorrelationMethod.PolicyRuleAndFingerprint);
        result.PolicyRuleMatchCount.Should().Be(1);
        result.FuzzyMatchCount.Should().Be(0);
    }

    [SkippableFact]
    public void Correlate_usesFuzzyMatch_whenPolicyRuleMissing_andLabelsPossibleMatch()
    {
        ArchitectureFinding left = Finding("left-1", policyRuleId: null, "Security", "Public storage");
        ArchitectureFinding right = Finding("right-1", policyRuleId: null, "Security", "Public storage");

        CrossReviewFindingCorrelationResult result = _sut.Correlate([left], [right]);

        result.MatchedPairs.Should().ContainSingle();
        result.MatchedPairs[0].Method.Should().Be(FindingCorrelationMethod.MessageCategoryFuzzy);
        result.FuzzyMatchCount.Should().Be(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Correlate_reservesPolicyMatchBeforeFuzzyCandidate(bool exactFirst)
    {
        ArchitectureFinding possible = Finding("left-possible", null, "Security", "Public storage");
        ArchitectureFinding exact = Finding("left-policy", "rule-a", "Security", "Public storage");
        ArchitectureFinding right = Finding("right-policy", "rule-a", "Security", "Public storage");
        ArchitectureFinding[] left = exactFirst ? [exact, possible] : [possible, exact];

        CrossReviewFindingCorrelationResult result = _sut.Correlate(left, [right]);

        FindingCorrelationPair pair = Assert.Single(result.MatchedPairs);
        Assert.Equal("left-policy", pair.LeftFindingId);
        Assert.Equal("right-policy", pair.RightFindingId);
        Assert.Equal(FindingCorrelationMethod.PolicyRuleAndFingerprint, pair.Method);
        Assert.Equal(new[] { "left-possible" }, result.UnmatchedLeftFindingIds);
        Assert.Empty(result.UnmatchedRightFindingIds);
    }

    [Fact]
    public void Correlate_usesFirstRowForDuplicateIdsAndPreservesLeftOrder()
    {
        ArchitectureFinding possible = Finding("left-possible", null, "Security", "Public storage");
        ArchitectureFinding exact = Finding("left-policy", "rule-a", "Security", "Public storage");
        ArchitectureFinding duplicatedLeft = Finding("LEFT-POLICY", null, "Cost", "Unused disks");
        ArchitectureFinding right = Finding("right-policy", "rule-a", "Security", "Public storage");
        ArchitectureFinding rightDuplicate = Finding("RIGHT-POLICY", "rule-other", "Cost", "Unused disks");
        ArchitectureFinding fuzzyRight = Finding("right-possible", null, "Security", "Public storage");
        ArchitectureFinding unusedRight = Finding("right-unmatched", null, "Cost", "Unused disks");

        CrossReviewFindingCorrelationResult result = _sut.Correlate(
            [possible, exact, duplicatedLeft], [right, rightDuplicate, fuzzyRight, unusedRight]);

        Assert.Collection(result.MatchedPairs,
            pair =>
            {
                Assert.Equal("left-possible", pair.LeftFindingId);
                Assert.Equal("right-possible", pair.RightFindingId);
                Assert.Equal(FindingCorrelationMethod.MessageCategoryFuzzy, pair.Method);
            },
            pair =>
            {
                Assert.Equal("left-policy", pair.LeftFindingId);
                Assert.Equal("right-policy", pair.RightFindingId);
                Assert.Equal(FindingCorrelationMethod.PolicyRuleAndFingerprint, pair.Method);
            });
        Assert.Equal(new[] { "right-unmatched" }, result.UnmatchedRightFindingIds);
    }

    private static ArchitectureFinding Finding(
        string findingId,
        string? policyRuleId,
        string category,
        string message) =>
        new()
        {
            FindingId = findingId,
            PolicyRuleId = policyRuleId,
            Category = category,
            Message = message,
        };
}
