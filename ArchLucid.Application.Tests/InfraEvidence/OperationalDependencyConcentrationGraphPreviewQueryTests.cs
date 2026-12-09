using ArchLucid.Application.InfraEvidence.OperationalImpact;
using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

public sealed class OperationalDependencyConcentrationGraphPreviewQueryTests
{
    [Fact]
    public void TryParseExplicitN2Pairs_parses_pipe_delimited_pairs()
    {
        bool ok = OperationalDependencyConcentrationGraphPreviewQuery.TryParseExplicitN2Pairs(
            "dns-a|dns-b,shared-dns|identity",
            out IReadOnlyList<IReadOnlyList<string>> pairs,
            out string? failure);

        ok.Should().BeTrue();
        failure.Should().BeNull();
        pairs.Should().HaveCount(2);
        pairs[0].Should().Equal("dns-a", "dns-b");
    }
}