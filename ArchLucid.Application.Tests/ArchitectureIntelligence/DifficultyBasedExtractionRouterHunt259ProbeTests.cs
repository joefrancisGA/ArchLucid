using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class DifficultyBasedExtractionRouterHunt259ProbeTests
{
    private readonly DifficultyBasedExtractionRouter _router = new();

    [Fact]
    public void Extract_does_not_emit_ownership_gap_for_guillemet_owner_label_with_unowned()
    {
        IReadOnlyList<ArchitectureModelElement> elements = _router.Extract(
            "RACI liste \u00ABowner\u00BB plateforme. Legacy racks remain unowned.",
            "guillemet-owner");

        elements.Should().NotContain(element =>
            element.Kind == ArchitectureElementKind.OperationalOwnership
            && element.Name.Contains("Unowned component", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Classify_returns_human_review_for_cmmc_level_2_hyphenated_shorthand()
    {
        _router.Classify("Workbook section: cmmc-level-2 attestation controls.")
            .Should()
            .Be(ExtractionDifficulty.HumanReviewRequired);
    }

    [Fact]
    public void Extract_tags_target_lifecycle_scope_after_horizontal_bar_to_be_header()
    {
        string header = "to\u2015be";
        IReadOnlyList<ArchitectureModelElement> elements = _router.Extract(
            $"""
            as is
            component: billing
            {header}
            component: billing v2
            """,
            "horizontal-bar-to-be");

        elements.Should().Contain(element =>
            element.Kind == ArchitectureElementKind.Component
            && element.Name.Contains("billing v2", StringComparison.OrdinalIgnoreCase)
            && element.LifecycleScope == ArchitectureLifecycleScope.TargetState);
    }

    [Fact]
    public void Classify_returns_human_review_for_data_protection_with_medium_mathematical_space()
    {
        string phrase = "data\u205Fprotection";
        _router.Classify($"Policies must satisfy {phrase} controls.")
            .Should()
            .Be(ExtractionDifficulty.HumanReviewRequired);
    }

    [Fact]
    public void Classify_returns_human_review_for_regulatory_keyword_on_pipe_table_continuation_line()
    {
        string source =
            """
            | Role | Notes |
            |------|-------|
            | SOC  | 2     |
            | attestation | required |
            """;

        _router.Classify(source)
            .Should()
            .Be(ExtractionDifficulty.HumanReviewRequired);
    }
}
