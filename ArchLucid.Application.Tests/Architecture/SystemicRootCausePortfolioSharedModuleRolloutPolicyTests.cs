using ArchLucid.Application.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioSharedModuleRolloutPolicyTests
{
    [Fact]
    public void AppendRolloutAdvisoryGaps_maps_concentration_definite_to_rollout_risk()
    {
        List<string> advisoryGaps = [];

        SystemicRootCausePortfolioSharedModuleRolloutPolicy.AppendRolloutAdvisoryGaps(
            sharedModulePreferenceActive: true,
            ["concentration_definite:dns-a:svc-1"],
            advisoryGaps);

        advisoryGaps.Should().Contain("shared_module_rollout_concentration_risk");
    }
}