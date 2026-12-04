using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Decisioning")]
public sealed class FindingSemanticSupportBandScorerTests
{
    [Fact]
    public void Score_exact_quote_overlap_returns_supported()
    {
        const string citation =
            "The API gateway terminates TLS and forwards traffic to the internal router service.";

        const string finding =
            "The API gateway terminates TLS and forwards traffic to the internal router service.";

        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            finding,
            [citation]);

        band.Should().Be(FindingSemanticSupportBand.Supported);
    }

    [Fact]
    public void Score_disjoint_content_tokens_returns_unsupported()
    {
        const string citation =
            "Kubernetes ingress controller exposes the storefront workload on port 443.";

        const string finding =
            "PostgreSQL firewall rules allow unrestricted storage account access from the public internet.";

        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            finding,
            [citation]);

        band.Should().Be(FindingSemanticSupportBand.Unsupported);
    }

    [Fact]
    public void Score_paraphrase_with_partial_overlap_returns_unchecked()
    {
        const string citation =
            "The API gateway terminates TLS and forwards traffic to the internal router service.";

        const string finding =
            "Gateway layer provides encrypted transport before requests reach the router tier.";

        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            finding,
            [citation]);

        band.Should().Be(FindingSemanticSupportBand.Unchecked);
    }

    [Fact]
    public void Score_does_not_make_an_exact_quote_by_joining_separate_excerpts()
    {
        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            "The garden office opens every Thursday",
            [
                "The garden office",
                "opens every Thursday",
            ]);

        band.Should().Be(FindingSemanticSupportBand.Unchecked);
    }

    [Fact]
    public void Score_normalizes_whitespace_within_a_single_excerpt()
    {
        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            "The garden office opens every Thursday",
            ["the garden office\n  opens every Thursday"]);

        band.Should().Be(FindingSemanticSupportBand.Supported);
    }

    [Fact]
    public void Score_empty_citations_returns_not_scored_for_provenance_gate()
    {
        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            "Firewall allows public ingress on database subnet.",
            []);

        band.Should().Be(FindingSemanticSupportBand.NotScored);
    }

    [Fact]
    public void Score_exact_quote_in_one_of_multiple_citation_excerpts_returns_supported()
    {
        const string docExcerpt = "doc:architecture-overview — subnet isolation is required for payment data.";
        const string diagramExcerpt = "diagram:payment-flow — gateway forwards authenticated requests only.";

        const string finding = "subnet isolation is required for payment data.";

        FindingSemanticSupportBand band = FindingSemanticSupportBandScorer.Score(
            finding,
            [docExcerpt, diagramExcerpt]);

        band.Should().Be(FindingSemanticSupportBand.Supported);
    }
}
