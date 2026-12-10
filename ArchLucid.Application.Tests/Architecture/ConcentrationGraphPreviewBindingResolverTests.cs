using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class ConcentrationGraphPreviewBindingResolverTests
{
    [Fact]
    public void Resolve_portfolio_compare_merges_explicit_graph_preview_contingencies()
    {
        SystemicRootCausePortfolioCompareRequest request = new()
        {
            ConcentrationGraphPreviewOptions = new OperationalDependencyConcentrationGraphPreviewOptions
            {
                MaxContingencies = 8,
                ExplicitContingencies =
                [
                    new() { UnavailableDependencyIds = ["dns-a"] },
                ],
            },
        };

        ConcentrationGraphPreviewBindingResolver.Resolution resolution =
            ConcentrationGraphPreviewBindingResolver.Resolve(request);

        resolution.WantsConcentration.Should().BeTrue();
        resolution.ConcentrationContingencies.Should().ContainSingle()
            .Which.UnavailableDependencyIds.Should().Equal("dns-a");
        resolution.GraphBinding!.MaxContingencies.Should().Be(8);
    }

    [Fact]
    public void ResolveSharedModuleRollout_forces_recorded_concentration_when_compare_omits_flags()
    {
        SystemicRootCausePortfolioCompareRequest request = new();

        ConcentrationGraphPreviewBindingResolver.Resolution resolution =
            ConcentrationGraphPreviewBindingResolver.ResolveSharedModuleRollout(request);

        resolution.WantsConcentration.Should().BeTrue();
        resolution.IncludeRecordedConcentrationPreview.Should().BeTrue();
    }
}