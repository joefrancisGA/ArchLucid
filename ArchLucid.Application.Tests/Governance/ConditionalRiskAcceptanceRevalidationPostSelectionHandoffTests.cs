using ArchLucid.Application.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationPostSelectionHandoffTests
{
    [Fact]
    public void Deferred_handoff_treats_selected_ids_as_review_required_open_reviews()
    {
        Guid id = Guid.NewGuid();
        List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps =
        [
            new(id.ToString("D"), ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired),
        ];

        ConditionalRiskAcceptanceReconsiderationPreview.Preview preview =
            ConditionalRiskAcceptanceReconsiderationPreview.Project(
                steps,
                previouslyOpenReviews: new HashSet<string>(StringComparer.Ordinal));

        preview.OpenReviews.Should().ContainSingle().Which.Should().Be(id.ToString("D"));
        preview.NoticeIntents.Should().ContainSingle();
    }
}