using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowArchitect;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathConfidenceBandParityTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PathId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Theory]
    [InlineData(PathConfidenceBand.Confirmed)]
    [InlineData(PathConfidenceBand.HighlyLikely)]
    [InlineData(PathConfidenceBand.Probable)]
    [InlineData(PathConfidenceBand.Possible)]
    [InlineData(PathConfidenceBand.InsufficientEvidence)]
    public void ResolveWeakestHopBand_single_hop_matches_guard(PathConfidenceBand band)
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops = [CreateHop(1, band)];

        PathConfidenceBand resolverBand = SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand(hops);
        (PathConfidenceBand guardBand, _, _) = SecurityEvidencePathGuard.ComputeWeakestLink(hops);

        resolverBand.Should().Be(guardBand).And.Be(band);
    }

    [Fact]
    public void WeakestHopBand_matches_guard_ComputeWeakestLink_for_mixed_bands()
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
        [
            CreateHop(1, PathConfidenceBand.Confirmed),
            CreateHop(2, PathConfidenceBand.Probable),
            CreateHop(3, PathConfidenceBand.HighlyLikely),
        ];

        PathConfidenceBand resolverBand = SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand(hops);
        (PathConfidenceBand guardBand, int ordinal, _) = SecurityEvidencePathGuard.ComputeWeakestLink(hops);

        resolverBand.Should().Be(guardBand).And.Be(PathConfidenceBand.Probable);
        ordinal.Should().Be(2);
    }

    [Fact]
    public void ResolveWeakestHopBand_empty_hops_returns_Possible_while_guard_throws()
    {
        SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand([])
            .Should()
            .Be(PathConfidenceBand.Possible);

        Action act = () => SecurityEvidencePathGuard.ComputeWeakestLink([]);

        act.Should().Throw<InvalidOperationException>();
    }

    private static SecurityEvidencePathHopRecord CreateHop(int ordinal, PathConfidenceBand band) =>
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
            HopConfidenceBand = band,
            EvidenceReference = $"ref-{ordinal}",
        };
}
