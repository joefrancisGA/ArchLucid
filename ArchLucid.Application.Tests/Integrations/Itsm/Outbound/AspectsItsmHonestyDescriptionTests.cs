using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.User;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Tests.Integrations.Itsm.Outbound;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AspectsItsmHonestyDescriptionTests
{
    [Theory]
    [InlineData("Notes include the words Rehearsal honesty: in discussion.")]
    [InlineData("Rehearsal honesty: is a section title in the instructions.")]
    public void Stamps_rehearsal_details_even_if_the_description_mentions_the_heading(string original)
    {
        ItsmOutboundCareerHonestyStamp stamp = RehearsalStamp();

        (string summary, string description) = ItsmOutboundCareerHonestyPresenter.Apply("Review finding", original, stamp);

        Assert.Equal("[Rehearsal] Review finding", summary);
        Assert.StartsWith($"Rehearsal honesty:{Environment.NewLine}- structuralExecutionMode: Simulator", description);
        Assert.Contains("- workingCareerRehearsalDoor: rehearsal", description);
        Assert.EndsWith(original, description);
        Assert.Equal((summary, description), ItsmOutboundCareerHonestyPresenter.Apply(summary, description, stamp));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Preserves_an_existing_leading_rehearsal_section_across_platforms(string newline)
    {
        string description = $"Rehearsal honesty:{newline}Existing details{newline}{newline}Original body";
        const string summary = "[Rehearsal] Review finding";

        Assert.Equal((summary, description), ItsmOutboundCareerHonestyPresenter.Apply(summary, description, RehearsalStamp()));
    }

    [Fact]
    public void Leaves_career_real_ticket_content_unchanged()
    {
        ItsmOutboundCareerHonestyStamp stamp = ItsmOutboundCareerHonestyPresenter.Resolve(new RunSummaryDto
        {
            StructuralExecutionMode = StructuralExecutionMode.Real,
            WorkingCareerRehearsalDoor = WorkingCareerRehearsalDoorValues.Career,
        });

        Assert.Equal(("Review finding", "Original body"), ItsmOutboundCareerHonestyPresenter.Apply("Review finding", "Original body", stamp));
    }

    private static ItsmOutboundCareerHonestyStamp RehearsalStamp() =>
        ItsmOutboundCareerHonestyPresenter.Resolve(new RunSummaryDto
        {
            StructuralExecutionMode = StructuralExecutionMode.Simulator,
            WorkingCareerRehearsalDoor = WorkingCareerRehearsalDoorValues.Rehearsal,
        });
}
