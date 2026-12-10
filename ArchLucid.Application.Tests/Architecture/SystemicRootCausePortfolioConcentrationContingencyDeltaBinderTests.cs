using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioConcentrationContingencyDeltaBinderTests
{
    [Fact]
    public void Bind_maps_definite_preview_cases()
    {
        OperationalDependencyConcentrationGraphPreviewResponse graphPreview = new()
        {
            Preview = new OperationalDependencyConcentrationPreviewResponse
            {
                Cases =
                [
                    new()
                    {
                        UnavailableDependencyIds = ["dns-a"],
                        DefiniteNewCriticalOutages = ["svc-1"],
                    },
                ],
            },
        };

        var deltas = SystemicRootCausePortfolioConcentrationContingencyDeltaBinder.Bind(graphPreview, []);

        deltas.Should().ContainSingle();
        deltas[0].UnavailableDependencyIds.Should().Equal("dns-a");
        deltas[0].DefiniteNewCriticalOutages.Should().Equal("svc-1");
    }

    [Fact]
    public void Bind_parses_concentration_definite_gaps_when_preview_missing()
    {
        IReadOnlyList<string> gaps = ["concentration_definite:dns-a,dns-b:svc-1,svc-2"];

        var deltas = SystemicRootCausePortfolioConcentrationContingencyDeltaBinder.Bind(null, gaps);

        deltas.Should().ContainSingle();
        deltas[0].UnavailableDependencyIds.Should().Equal("dns-a", "dns-b");
        deltas[0].DefiniteNewCriticalOutages.Should().Equal("svc-1", "svc-2");
    }
}