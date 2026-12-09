using System.Text.Json;

using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.Tests.Governance;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityEvidencePathRankExplanationBuilderTests
{
    [Fact]
    public void BuildDimensionProse_includes_defender_posture_band_in_blast_radius_prose()
    {
        SecurityEvidencePathRecord path = new()
        {
            PathId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            PathKind = PathKind.ToxicCombination,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

        SecurityEvidencePathRankRecord rank = new()
        {
            PathId = path.PathId,
            TenantId = path.TenantId,
            SnapshotId = Guid.NewGuid(),
            RuleVersion = SecurityEvidencePathRankConstants.RuleVersion,
            TechnicalExposureScore = 3.0m,
            PrivilegeDepthScore = 2.0m,
            BlastRadiusScore = 2.25m,
            BusinessConsequenceScore = null,
            ConfidenceBandScore = 4.0m,
            CompositeSortScore = 2.5m,
            RankOrder = 1,
            ExplanationSummary = "sample",
            BreakdownJson =
                """
                [
                  {
                    "dimension": "BlastRadius",
                    "rawScore": 2.25,
                    "weight": 0.2,
                    "weightedContribution": 0.45,
                    "source": "resources:0+defender-posture-low"
                  }
                ]
                """,
            ComputedUtc = DateTime.UtcNow,
        };

        SecurityEvidencePathRankProse prose =
            SecurityEvidencePathRankExplanationBuilder.BuildDimensionProse(path, rank);

        prose.BlastRadius.Should().Contain("Defender posture band is Low");
        prose.BlastRadius.Should().NotContain("%");
        prose.BusinessConsequence.Should().Contain("was not stored");
    }

    [Fact]
    public void Rank_prose_does_not_claim_mitre_attack_technique_coverage()
    {
        SecurityEvidencePathRecord path = new()
        {
            PathId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            PathKind = PathKind.CapabilityToFlow,
            PathConfidenceBand = PathConfidenceBand.Probable,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

        SecurityEvidencePathRankRecord rank = new()
        {
            PathId = path.PathId,
            TenantId = path.TenantId,
            SnapshotId = Guid.NewGuid(),
            RuleVersion = SecurityEvidencePathRankConstants.RuleVersion,
            TechnicalExposureScore = 3.5m,
            PrivilegeDepthScore = 2.5m,
            BlastRadiusScore = 2.0m,
            BusinessConsequenceScore = null,
            ConfidenceBandScore = 3.0m,
            CompositeSortScore = 2.75m,
            RankOrder = 2,
            ExplanationSummary = SecurityEvidencePathRankExplanationBuilder.BuildSummary(
                path,
                technicalExposure: 3.5m,
                privilegeDepth: 2.5m,
                blastRadius: 2.0m,
                businessConsequence: null,
                confidenceBand: 3.0m,
                compositeSortScore: 2.75m),
            BreakdownJson = "[]",
            ComputedUtc = DateTime.UtcNow,
        };

        SecurityEvidencePathRankProse prose =
            SecurityEvidencePathRankExplanationBuilder.BuildDimensionProse(path, rank);

        string searchable = string.Join(
            ' ',
            [
                rank.ExplanationSummary,
                prose.TechnicalExposure,
                prose.PrivilegeDepth,
                prose.BlastRadius,
                prose.BusinessConsequence,
                prose.ConfidenceBand,
            ]);

        foreach (string techniqueId in LoadPinnedMitreAttackV20AiTechniqueIds())
        {
            searchable.Should().NotContain(techniqueId, because: "path rank is not ATT&CK labeling");
        }

        // Guard positive ATT&CK coverage claims, not honest disclaimers that cite MITRE by name.
        string[] forbiddenPositiveClaims =
        [
            "mapped to ATT&CK",
            "maps to MITRE",
            "MITRE ATT&CK coverage",
            "ATT&CK coverage",
            "ATT&CK technique label",
            "labeled with ATT&CK",
        ];

        string searchableLower = searchable.ToLowerInvariant();

        foreach (string claim in forbiddenPositiveClaims)
        {
            searchableLower.Should().NotContain(
                claim.ToLowerInvariant(),
                because: claim + " must not appear in rank prose");
        }
    }

    private static IReadOnlyList<string> LoadPinnedMitreAttackV20AiTechniqueIds()
    {
        string? repoRoot = DefaultPolicyPackCoverageTestSupport.TryFindRepoRoot();
        repoRoot.Should().NotBeNull(because: "tests must run from a repo checkout with docs/samples");

        string pinPath = Path.Combine(
            repoRoot!,
            "docs",
            "library",
            "mitre-attack-v20-ai-technique-pin.json");

        File.Exists(pinPath).Should().BeTrue(because: "MITRE v20 technique pin must exist for rank #5");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(pinPath));
        JsonElement techniques = document.RootElement.GetProperty("techniques");
        List<string> ids = new();

        foreach (JsonElement item in techniques.EnumerateArray())
        {
            string? id = item.GetProperty("id").GetString();
            id.Should().NotBeNullOrWhiteSpace();

            ids.Add(id!);
        }

        ids.Count.Should().Be(5);
        ids.Distinct(StringComparer.Ordinal).Count().Should().Be(5);

        return ids;
    }
}
