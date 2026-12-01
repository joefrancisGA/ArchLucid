using ArchLucid.Core.Manifest;

namespace ArchLucid.Core.Tests.Manifest;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ManifestReadModelSynopsisFormattingTests
{
    [Fact]
    public void Summary_preserves_the_selected_option_when_the_title_is_missing()
    {
        ResolvedArchitectureDecision decision = new()
        {
            SelectedOption = "  Managed gateway  ",
        };

        Assert.Equal("Managed gateway", Assert.Single(ManifestDecisionSynopsisFormatter.FormatTopSynopses([decision])));
    }

    [Fact]
    public void Summary_normalizes_line_endings_in_titles_options_and_rationales()
    {
        ResolvedArchitectureDecision titled = new() { Title = "Gateway\r\nchoice", SelectedOption = "Managed\nservice" };
        ResolvedArchitectureDecision rationaleOnly = new() { Rationale = "Prefer managed\rhosting" };

        Assert.Equal(
            new[] { "Gateway choice: Managed service", "Prefer managed hosting" },
            ManifestDecisionSynopsisFormatter.FormatTopSynopses([titled, rationaleOnly]));
    }

    [Fact]
    public void Commit_projection_formatter_preserves_legacy_labels()
    {
        ResolvedArchitectureDecision titled = new() { Title = "Gateway\r\nchoice", SelectedOption = "Managed\nservice" };
        ResolvedArchitectureDecision untitled = new() { SelectedOption = "Managed service", Rationale = "Standardize" };

        Assert.Equal("Gateway\r\nchoice: Managed\nservice", ManifestDecisionSynopsisFormatter.FormatSynopsis(titled));
        Assert.Equal("Standardize", ManifestDecisionSynopsisFormatter.FormatSynopsis(untitled));
        Assert.Equal("Architecture decision",
            ManifestDecisionSynopsisFormatter.FormatSynopsis(new ResolvedArchitectureDecision { SelectedOption = "Managed" }));
    }
}
