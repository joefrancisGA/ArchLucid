using ArchLucid.Application.Drafts;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Drafts;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Drafts;

[Trait("Category", "Unit")]
public sealed class ArchitectureDraftReviewReadinessValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" 123456789 ")]
    public void Missing_or_short_outcome_blocks_create_architecture_review(string? businessOutcome)
    {
        DraftRequestDocument draft = CreateReadyDocument();
        draft.BusinessOutcome = businessOutcome;

        Assert.Equal(new[] { "business outcome" }, ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(draft));
        Assert.Throws<InvalidOperationException>(() => ArchitectureDraftReviewReadinessValidator.EnsureReviewReady(draft));
    }

    [Theory]
    [InlineData(ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview)]
    [InlineData("Skipped — not a stored constraint.")]
    public void EvaluateBlockers_WhenOnlyUnknownQualityAttribute_ReturnsStructuredBriefPlaceholderBlocker(string placeholder)
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints = [placeholder];
        document.StructuredBrief.ConfirmedAssumptions = [placeholder];
        document.StructuredBrief.QualityAttribute = placeholder;

        IReadOnlyList<string> blockers = ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document);

        blockers.Should().Contain("structured brief placeholders");
    }

    [Fact]
    public void EvaluateBlockers_WhenUnknownSentinelInConstraintsAndAssumptions_ReturnsStructuredBriefPlaceholderBlocker()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints = [ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview];
        document.StructuredBrief.ConfirmedAssumptions = [ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview];

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document)
            .Should()
            .Contain("structured brief placeholders");
    }

    [Fact]
    public void EnsureReviewReady_ThrowsWhenConstraintsAndAssumptionsAreUnknown()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints = [ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview];
        document.StructuredBrief.ConfirmedAssumptions = [ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview];

        Action act = () => ArchitectureDraftReviewReadinessValidator.EnsureReviewReady(document);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*structured brief placeholders*");
    }

    [Fact]
    public void EvaluateBlockers_WhenLegacyMinimumOnly_ReturnsEmpty()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief = new ArchitectureDraftStructuredBrief();

        IReadOnlyList<string> blockers = ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document);

        blockers.Should().NotContain("constraints");
        blockers.Should().NotContain("assumptions");
        blockers.Should().BeEmpty();
    }

    [Fact]
    public void EvaluateBlockers_WhenQualitativeQualityAttributesOnly_ReturnsEmpty()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.QualityAttribute = "defense in depth; zero trust";

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document).Should().BeEmpty();
    }

    [Fact]
    public void EvaluateBlockers_WhenConstraintsAndAssumptionsEmpty_ReturnsEmpty()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints.Clear();
        document.StructuredBrief.ConfirmedAssumptions.Clear();

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document).Should().BeEmpty();
    }

    [Fact]
    public void EvaluateBlockers_WhenStructuredBriefComplete_ReturnsEmpty()
    {
        DraftRequestDocument document = CreateReadyDocument();

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document).Should().BeEmpty();
    }

    [Fact]
    public void EnsureReviewReady_DoesNotThrowWhenConstraintsAreEmpty()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints.Clear();

        Action act = () => ArchitectureDraftReviewReadinessValidator.EnsureReviewReady(document);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureReviewReady_DoesNotThrowWhenQualityAttributeMissing()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.QualityAttribute = "";

        Action act = () => ArchitectureDraftReviewReadinessValidator.EnsureReviewReady(document);

        act.Should().NotThrow();
    }

    [Fact]
    public void EvaluateBlockers_SkipsNonCreateArchitectureWorkflow()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.WorkflowIntent = ArchitectureWorkflowIntent.StartReview;
        document.StructuredBrief = new ArchitectureDraftStructuredBrief
        {
            ConfirmedConstraints = [ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview],
        };

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document).Should().BeEmpty();
    }

    [Fact]
    public void EvaluateBlockers_AllowsMixedSentinelAndConfirmedConstraint()
    {
        DraftRequestDocument document = CreateReadyDocument();
        document.StructuredBrief.ConfirmedConstraints =
        [
            ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview,
            "Private endpoints required",
        ];

        ArchitectureDraftReviewReadinessValidator.EvaluateBlockers(document).Should().BeEmpty();
    }

    private static DraftRequestDocument CreateReadyDocument() => new()
    {
        FreeTextIntent =
            "We are designing a governed workflow platform for analysts with authentication, auditable evidence trails, and exportable architecture reviews.",
        BusinessOutcome = "Reduce cycle time for governed architecture reviews.",
        SystemName = "Claims intake",
        WorkflowIntent = ArchitectureWorkflowIntent.CreateArchitecture,
        ActorSet = new ActorSet
        {
            Actors =
            [
                new ActorDescriptor
                {
                    Label = "Primary operator",
                    Kind = ActorKind.Human,
                    TrustOrigin = TrustOrigin.Internal,
                    Contract = InteractionContract.Sync,
                    Origin = ActorOrigin.Asserted,
                    Confidence = 100,
                },
            ],
        },
        StructuredBrief = new ArchitectureDraftStructuredBrief
        {
            ConfirmedConstraints = ["Private endpoints required"],
            ConfirmedAssumptions = ["Team operates in a single region"],
            QualityAttribute = "RTO 4 hours",
        },
    };
}
