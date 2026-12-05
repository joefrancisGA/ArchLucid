using ArchLucid.Contracts.Findings;
using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Decisioning")]
public sealed class FindingSemanticSupportBandOverlayScoringTests
{
    [Fact]
    public void ScoreFinding_hashes_evidence_refs_and_preserves_existing_band()
    {
        Finding finding = new()
        {
            FindingId = "f-1",
            Title = "Title",
            Rationale = "Firewall allows public ingress on database subnet.",
            SemanticSupportBand = FindingSemanticSupportBand.NotScored,
            EvidenceRefs = ["doc:subnet-policy — deny public database ingress."],
        };

        FindingSemanticSupportBandOverlayScoreResult score = FindingSemanticSupportBandOverlayScoring.ScoreFinding(finding);

        score.Band.Should().Be(FindingSemanticSupportBand.NotScored);
        score.ScorerVersion.Should().Be(FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV1);
        score.EvidenceExcerptHashSha256.Should().NotBeNullOrWhiteSpace();
        score.EvidenceExcerptHashSha256!.Length.Should().Be(64);
    }

    [Fact]
    public void ScoreFinding_stamps_supplied_scorer_version_without_rescoring_assigned_band()
    {
        Finding finding = new()
        {
            FindingId = "f-llm",
            Title = "Paraphrase",
            Rationale = "Storefront TLS terminates at the gateway.",
            SemanticSupportBand = FindingSemanticSupportBand.Supported,
            EvidenceRefs = ["The API gateway terminates TLS for the storefront."],
        };

        FindingSemanticSupportBandOverlayScoreResult score = FindingSemanticSupportBandOverlayScoring.ScoreFinding(
            finding,
            FindingSemanticSupportBandScorerVersions.As099LlmFinalizeV1);

        score.Band.Should().Be(FindingSemanticSupportBand.Supported);
        score.ScorerVersion.Should().Be(FindingSemanticSupportBandScorerVersions.As099LlmFinalizeV1);
    }

    [Fact]
    public void Newly_scored_partitions_have_distinct_repeatable_audit_identity()
    {
        var multiline = Claim(["The garden office\nopens every Thursday"]);
        var split = Claim(["The garden office", "opens every Thursday"]);
        var singleScore = FindingSemanticSupportBandOverlayScoring.ScoreFinding(multiline);
        var splitScore = FindingSemanticSupportBandOverlayScoring.ScoreFinding(split);

        singleScore.Band.Should().Be(FindingSemanticSupportBand.Supported);
        splitScore.Band.Should().Be(FindingSemanticSupportBand.Unchecked);
        singleScore.ScorerVersion.Should().Be(FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV2);
        splitScore.ScorerVersion.Should().Be(singleScore.ScorerVersion);
        singleScore.EvidenceExcerptHashSha256.Should().NotBeNullOrWhiteSpace();
        splitScore.EvidenceExcerptHashSha256.Should().NotBe(singleScore.EvidenceExcerptHashSha256);
        FindingSemanticSupportBandOverlayScoring.ScoreFinding(split).Should().Be(splitScore);
    }

    [Fact]
    public void Emitted_stamp_is_preserved_without_relabeling_or_rehashing_a_legacy_band()
    {
        var emitted = Claim(["The garden office", "opens every Thursday"]);
        FindingSemanticSupportBandEmissionApplicator.Apply([emitted]);
        var current = FindingSemanticSupportBandOverlayScoring.ScoreFinding(emitted);
        emitted.SemanticSupportBandScorerVersion.Should().Be(FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV2);
        current.ScorerVersion.Should().Be(emitted.SemanticSupportBandScorerVersion);

        var legacy = Claim(["The garden office", "opens every Thursday"]);
        legacy.SemanticSupportBand = FindingSemanticSupportBand.Supported;
        var original = FindingSemanticSupportBandOverlayScoring.ScoreFinding(legacy);
        original.Band.Should().Be(FindingSemanticSupportBand.Supported);
        original.ScorerVersion.Should().Be(FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV1);
        original.EvidenceExcerptHashSha256.Should().Be("965d3ee8fe2844826fe4eeafd59eb4188aba0e3389cc4c27d24f56dc5e8112e7");
    }

    private static Finding Claim(List<string> excerpts) => new()
    {
        FindingId = "claim", Title = "Opening hours", Rationale = "The garden office opens every Thursday",
        EvidenceRefs = excerpts,
    };
}
