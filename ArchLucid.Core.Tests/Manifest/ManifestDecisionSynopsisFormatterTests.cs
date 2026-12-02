using ArchLucid.Core.Manifest;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Manifest;

[Trait("Suite", "Core")]
public sealed class ManifestDecisionSynopsisFormatterTests
{
    [Fact]
    public void FormatSynopsis_prefers_title_and_selected_option()
    {
        ResolvedArchitectureDecision decision = new()
        {
            Title = "API gateway",
            SelectedOption = "Azure Application Gateway",
            Rationale = "Long rationale that should not win when title and option exist.",
        };

        string synopsis = ManifestDecisionSynopsisFormatter.FormatSynopsis(decision);

        synopsis.Should().Be("API gateway: Azure Application Gateway");
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    [InlineData("\u2028")]
    public void FormatTopSynopses_flattens_line_breaks_in_a_decision_excerpt(string lineBreak)
    {
        ResolvedArchitectureDecision decision = new()
        {
            Title = "Managed" + lineBreak + "database",
            SelectedOption = "Regional" + lineBreak + "deployment",
        };

        ManifestDecisionSynopsisFormatter.FormatTopSynopses([decision])
            .Should().Equal("Managed database: Regional deployment");
    }

    [Fact]
    public void FormatTopSynopses_keeps_only_complete_characters_when_truncated()
    {
        const string symbol = "\U0001F4A1";

        int maxContentLength = GetMaxSynopsisContentLengthExcludingEllipsis();

        int bodyLengthThatKeepsSymbol = maxContentLength - symbol.Length;
        int bodyLengthThatDropsSymbol = bodyLengthThatKeepsSymbol + 1;

        AssertTruncation(bodyLengthThatKeepsSymbol, keepSymbol: true);
        AssertTruncation(bodyLengthThatDropsSymbol, keepSymbol: false);

        void AssertTruncation(int bodyLength, bool keepSymbol)
        {
            string body = new('x', bodyLength);
            ResolvedArchitectureDecision decision = new()
            {
                Rationale = body + symbol + " tail",
            };

            ManifestDecisionSynopsisFormatter.FormatTopSynopses([decision])
                .Should().Equal(body + (keepSymbol ? symbol : "") + "…");
        }
    }

    private static int GetMaxSynopsisContentLengthExcludingEllipsis()
    {
        ResolvedArchitectureDecision decision = new()
        {
            // Ensure we exceed any configured cap so the formatter truncates.
            Rationale = new string('x', 1000),
        };

        string synopsis = ManifestDecisionSynopsisFormatter.FormatTopSynopses([decision])[0];
        synopsis.Should().EndWith("…");

        return synopsis.Length - "…".Length;
    }

    [Fact]
    public void FormatSynopsis_preserves_legacy_text_for_sealed_projection_recovery()
    {
        ResolvedArchitectureDecision decision = new() { Rationale = "First line\r\nSecond line" };

        ManifestDecisionSynopsisFormatter.FormatSynopsis(decision)
            .Should().Be("First line\r\nSecond line");
    }

    [Fact]
    public void FormatTopSynopses_caps_count_and_skips_empty_rows()
    {
        IReadOnlyList<ResolvedArchitectureDecision> decisions =
        [
            new ResolvedArchitectureDecision { Title = "One", SelectedOption = "A" },
            new ResolvedArchitectureDecision { Title = " ", SelectedOption = " " },
            new ResolvedArchitectureDecision { Title = "Two", SelectedOption = "B" },
            new ResolvedArchitectureDecision { Title = "Three", SelectedOption = "C" },
            new ResolvedArchitectureDecision { Title = "Four", SelectedOption = "D" },
        ];

        IReadOnlyList<string> synopses = ManifestDecisionSynopsisFormatter.FormatTopSynopses(decisions, maxCount: 3);

        synopses.Should().HaveCount(3);
        synopses[0].Should().Be("One: A");
        synopses[1].Should().Be("Two: B");
        synopses[2].Should().Be("Three: C");
    }
}
