using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityEvidencePathRankExplanationBuilderTests
{
    private static readonly string[] PinnedMitreAttackV20AiTechniqueIds =
    [
        "T1698",
        "T1699",
        "T1700",
        "T1608.007",
        "T1685.007",
    ];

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

        foreach (string techniqueId in PinnedMitreAttackV20AiTechniqueIds)
        {
            searchable.Should().NotContain(techniqueId, because: "path rank is not ATT&CK labeling");
        }

        searchable.Should().NotContain("MITRE", because: "path rank is not ATT&CK labeling");
        searchable.Should().NotContain("ATT&CK", because: "path rank is not ATT&CK labeling");
        searchable.Should().NotContain("prompt injection", because: "rank dimensions are topology-only");
    }
}
