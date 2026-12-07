using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathExplanationValidatorTests
{
    private static readonly Guid PathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void FindDisallowedCitedEvidenceRefs_returns_unknown_refs_and_skips_whitespace()
    {
        IReadOnlyList<string> disallowed = SecurityEvidencePathExplanationValidator.FindDisallowedCitedEvidenceRefs(
            ["path:ok", " ", "foreign-ref", "PATH:OK"],
            ["path:ok"]);

        disallowed.Should().Equal("foreign-ref");
    }

    [Fact]
    public void FilterCitedEvidenceRefs_keeps_only_allowed_trimmed_distinct()
    {
        IReadOnlyList<string> filtered = SecurityEvidencePathExplanationValidator.FilterCitedEvidenceRefs(
            [" hop-1 ", "hop-2", "hop-1", " ", "missing"],
            ["hop-1", "hop-2"]);

        filtered.Should().Equal("hop-1", "hop-2");
    }

    [Fact]
    public void SelectAllowedEvidenceRefs_includes_path_hops_and_cut_points()
    {
        Guid cutPointId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
        [
            CreateHop(1, "snapshot:a"),
            CreateHop(2, " "),
            CreateHop(3, "snapshot:b"),
        ];
        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints =
        [
            new()
            {
                CutPointId = cutPointId,
                TenantId = TenantId,
                SnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            },
        ];

        IReadOnlyList<string> allowed =
            SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(PathId, hops, cutPoints);

        allowed.Should().Contain($"path:{PathId:D}");
        allowed.Should().Contain("snapshot:a");
        allowed.Should().Contain("snapshot:b");
        allowed.Should().Contain($"cut-point:{cutPointId:D}");
        allowed.Should().NotContain(" ");
    }

    private static SecurityEvidencePathHopRecord CreateHop(int ordinal, string evidenceReference) =>
        new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = PathId,
            TenantId = TenantId,
            HopOrdinal = ordinal,
            FromNodeId = $"from-{ordinal}",
            ToNodeId = $"to-{ordinal}",
            EdgeType = "edge",
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
            EvidenceReference = evidenceReference,
        };
}
