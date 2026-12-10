using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class DocumentationFalseClaimTestSupportTests
{
    [Fact]
    public void First_non_negated_match_skips_honest_attack_disclaimers()
    {
        DocumentationFalseClaimTestSupport.FirstNonNegatedPatternMatch(
                "SA09-rank-v1 does not assign technique IDs and provides no ATT&CK coverage score.",
                DocumentationFalseClaimTestSupport.FalseMitreAttackCoverageRe)
            .Should()
            .BeNull();

        DocumentationFalseClaimTestSupport.FirstNonNegatedPatternMatch(
                "Paths are not mapped to MITRE tactics automatically.",
                DocumentationFalseClaimTestSupport.FalseMappedToAttackRe)
            .Should()
            .BeNull();

        DocumentationFalseClaimTestSupport.FirstNonNegatedPatternMatch(
                "This path does not provide ATT&CK coverage.",
                DocumentationFalseClaimTestSupport.FalseMitreAttackCoverageRe)
            .Should()
            .BeNull();
    }

    [Fact]
    public void First_non_negated_match_flags_positive_attack_claims()
    {
        DocumentationFalseClaimTestSupport.FirstNonNegatedPatternMatch(
                "Paths receive MITRE ATT&CK coverage automatically.",
                DocumentationFalseClaimTestSupport.FalseMitreAttackCoverageRe)
            .Should()
            .NotBeNull();

        DocumentationFalseClaimTestSupport.FirstNonNegatedPatternMatch(
                "Each path is mapped to MITRE techniques.",
                DocumentationFalseClaimTestSupport.FalseMappedToAttackRe)
            .Should()
            .NotBeNull();
    }
}