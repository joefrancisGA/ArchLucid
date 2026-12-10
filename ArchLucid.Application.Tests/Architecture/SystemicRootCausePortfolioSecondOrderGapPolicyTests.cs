using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRootCausePortfolioSecondOrderGapPolicyTests
{
    [Fact]
    public void BlocksRecommendation_ignores_hypothesis_only_shared_failure_domain_gaps()
    {
        IReadOnlyList<string> gaps =
        [
            "shared_failure_domain_hypothesis:primary+standby",
            "concentration_completeness:partial_collection",
        ];

        SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(gaps).Should().BeFalse();
    }

    [Fact]
    public void BlocksRecommendation_when_confirmed_shared_failure_domain_present()
    {
        IReadOnlyList<string> gaps = ["shared_failure_domain:primary+standby"];

        SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(gaps).Should().BeTrue();
    }

    [Fact]
    public void TryFormatSharedFailureDomainGap_uses_hypothesis_prefix_when_not_confirmed()
    {
        FailureDomainIndependenceAdvisoryResponse advisory = new()
        {
            Verdict = "shared",
            SharedDependencies =
            [
                new FailureDomainSharedDependencyReceipt
                {
                    Kind = "dns",
                    DependencyId = "resolver",
                    ProvenanceBasis = "hypothesis",
                },
            ],
        };

        string? gap = SystemicRootCausePortfolioSecondOrderGapPolicy.TryFormatSharedFailureDomainGap(
            advisory,
            "primary",
            "standby");

        gap.Should().Be("shared_failure_domain_hypothesis:primary+standby");
    }

    [Fact]
    public void RequiresHumanApprovalForReadyOption_when_hypothesis_shared_failure_domain()
    {
        IReadOnlyList<string> gaps = ["shared_failure_domain_hypothesis:primary+standby"];

        SystemicRootCausePortfolioSecondOrderGapPolicy.RequiresHumanApprovalForReadyOption(gaps).Should().BeTrue();
    }

    [Fact]
    public void RequiresHumanApprovalForReadyOption_false_when_no_material_gaps()
    {
        SystemicRootCausePortfolioSecondOrderGapPolicy.RequiresHumanApprovalForReadyOption([]).Should().BeFalse();
    }

    [Fact]
    public void AppendConcentrationDeltaAdvisoryGap_adds_fnd148_bound_code_when_deltas_present()
    {
        List<string> advisoryGaps = [];

        SystemicRootCausePortfolioSecondOrderGapPolicy.AppendConcentrationDeltaAdvisoryGap(
            [new SystemicRootCausePortfolioConcentrationContingencyDelta { UnavailableDependencyIds = ["dns-a"] }],
            advisoryGaps);

        advisoryGaps.Should().Contain("second_order_fnd148_contingency_delta_bound");
    }

    [Fact]
    public void AppendAdvisoryGapCodes_maps_privilege_concentration_tokens()
    {
        List<string> advisoryGaps = [];

        SystemicRootCausePortfolioSecondOrderGapPolicy.AppendAdvisoryGapCodes(
            [
                "privilege_concentration_hypothesis:path:aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                "privilege_concentration:resource:cccccccc-cccc-cccc-cccc-cccccccccccc",
            ],
            advisoryGaps);

        advisoryGaps.Should().Contain("second_order_privilege_concentration_hypothesis");
        advisoryGaps.Should().Contain("second_order_privilege_concentration");
    }
}