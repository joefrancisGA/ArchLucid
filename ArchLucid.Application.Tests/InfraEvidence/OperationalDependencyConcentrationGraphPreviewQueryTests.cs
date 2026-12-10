using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;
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

    [Fact]
    public void TryValidateOptions_maps_explicit_contingencies()
    {
        OperationalDependencyConcentrationGraphPreviewOptions options = new()
        {
            MaxContingencies = 12,
            IncludeAutoN2Contingencies = true,
            ExplicitContingencies =
            [
                new() { UnavailableDependencyIds = ["dns-a", "dns-b"] },
            ],
        };

        bool ok = OperationalDependencyConcentrationGraphPreviewQuery.TryValidateOptions(
            options,
            out int budget,
            out bool includeAutoN2,
            out IReadOnlyList<IReadOnlyList<string>> pairs,
            out string? failure);

        ok.Should().BeTrue();
        failure.Should().BeNull();
        budget.Should().Be(12);
        includeAutoN2.Should().BeTrue();
        pairs.Should().ContainSingle().Which.Should().Equal("dns-a", "dns-b");
    }
}