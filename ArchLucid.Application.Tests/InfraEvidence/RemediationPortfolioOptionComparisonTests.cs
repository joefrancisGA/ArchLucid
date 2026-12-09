using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

using static ArchLucid.Application.Tests.InfraEvidence.RemediationPortfolioOptimizationTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationPortfolioOptionComparisonTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
    private static readonly PortfolioOption[] Options =
    [
        new("resource", RemediationCausalLayer.Resource, ["resource-a", "resource-b"]),
        new("module", RemediationCausalLayer.SharedModule, ["module"]),
        new("guardrail", RemediationCausalLayer.Guardrail, ["guardrail"]),
    ];

    [Fact]
    public void Same_instance_does_not_gain_points_twice_and_lower_disruption_breaks_the_tie()
    {
        var fixture = World();
        var result = Compare(fixture, Receipt(fixture));
        Assert.Equal("module", result.BestReadyOption!.OptionId);
        Assert.Equal(12, result.BestReadyOption.Plan!.ModeledCoveragePoints);
        Assert.Equal(new[] { RemediationPrerequisite.Region, RemediationPrerequisite.Sku,
            RemediationPrerequisite.Quota, RemediationPrerequisite.Policy },
            result.BestReadyOption.Prerequisites.Select(row => row.Requirement));
        Assert.All(result.BestReadyOption.Prerequisites, row =>
        {
            Assert.Equal(RemediationPrerequisiteState.Met, row.State);
            Assert.Equal($"fixture-module-{row.Requirement}", row.EvidenceId);
        });
        Assert.Equal(["instance-a", "instance-b"], result.BestReadyOption.Plan.CoveredScenarioIds);
        Assert.Equal(12, result.Options.Single(row => row.OptionId == "resource").Plan!.ModeledCoveragePoints);
        Assert.Equal(7, result.Options.Single(row => row.OptionId == "guardrail").Plan!.ModeledCoveragePoints);
    }

    // Hand-labelled Azure test worlds. These are evidence inputs, not claims about Azure SKU availability.
    // The lower-disruption module wins only with all four checks; fallback has verified eligibility.
    [Theory]
    [InlineData("different-region", "Region", false)]
    [InlineData("unsupported-sku", "Sku", false)]
    [InlineData("quota-exhausted", "Quota", false)]
    [InlineData("policy-denied", "Policy", false)]
    [InlineData("quota-unknown", "Quota", true)]
    [InlineData("region-not-recorded", "Region", true)]
    public void Prerequisite_worlds_keep_blocked_or_conditional_plans_out_of_the_ready_choice(
        string world, string required, bool unknown)
    {
        var fixture = World();
        var proof = Receipt(fixture);
        var requirement = Enum.Parse<RemediationPrerequisite>(required);
        var rows = proof.Checks
            .Where(row => world != "region-not-recorded" || row.ActionId != "module" || row.Requirement != requirement)
            .Select(row => row.ActionId == "module" && row.Requirement == requirement
                ? row with { State = unknown ? RemediationPrerequisiteState.Unknown : RemediationPrerequisiteState.NotMet }
                : row).ToArray();

        var result = Compare(fixture, proof with { Checks = rows });
        var module = result.Options.Single(row => row.OptionId == "module");
        Assert.Equal(unknown ? PortfolioOptionStatus.PrerequisiteUnknown : PortfolioOptionStatus.PrerequisiteFailed, module.Status);
        Assert.Null(module.Plan);
        var assessed = Assert.Single(module.Prerequisites, row => row.Requirement == requirement);
        Assert.Equal(unknown ? RemediationPrerequisiteState.Unknown : RemediationPrerequisiteState.NotMet, assessed.State);
        Assert.Equal(unknown ? null : $"fixture-module-{requirement}", assessed.EvidenceId);
        Assert.Equal(3, module.Prerequisites.Count(row => row.State == RemediationPrerequisiteState.Met));
        Assert.Equal("resource", result.BestReadyOption!.OptionId);
        Assert.Equal(12, result.BestReadyOption.Plan!.ModeledCoveragePoints);
    }

    [Fact]
    public void Borrowed_stale_or_conflicting_checks_do_not_support_a_ready_plan()
    {
        var fixture = World();
        var proof = Receipt(fixture);
        Assert.Null(Compare(fixture, proof with { Pin = World().Pin }).BestReadyOption);
        Assert.Null(Compare(fixture, proof with { ExpiresAt = Now }).BestReadyOption);
        var duplicate = proof.Checks.Single(row => row.ActionId == "module" && row.Requirement == RemediationPrerequisite.Policy);
        var reviewed = Compare(fixture, proof with
        {
            Checks = proof.Checks.Append(duplicate with { State = RemediationPrerequisiteState.NotMet }).ToArray(),
        });
        Assert.Equal("resource", reviewed.BestReadyOption!.OptionId);
        var module = reviewed.Options.Single(row => row.OptionId == "module");
        Assert.Equal(PortfolioOptionStatus.PrerequisiteUnknown, module.Status);
        var contested = Assert.Single(module.Prerequisites, row => row.Requirement == RemediationPrerequisite.Policy);
        Assert.Equal(RemediationPrerequisiteState.Unknown, contested.State);
        Assert.Null(contested.EvidenceId);
    }

    [Fact]
    public void An_explicit_option_cannot_hide_a_required_action_or_exceed_the_budget()
    {
        var fixture = new Fixture([new("module"), new("required"), new("too-expensive", Cost: 7)], [],
            [new("module", "required", PortfolioRelationship.Requires)], budget: 5);
        var proof = Receipt(fixture);
        var result = RemediationPortfolioOptionComparison.Compare(fixture.Pin, fixture.Graph, fixture.Request,
            [new("module", RemediationCausalLayer.SharedModule, ["module"]),
             new("resource", RemediationCausalLayer.Resource, ["too-expensive"])], proof, Now)!;
        Assert.Equal(PortfolioOptionStatus.InvalidSelection, result.Options[0].Status);
        Assert.Equal(PortfolioOptionStatus.Infeasible, result.Options[1].Status);
        Assert.Null(result.BestReadyOption);
    }

    private static Fixture World() => new(
        [new("resource-a", Cost: 2, Disruption: 2), new("resource-b", Cost: 2, Disruption: 2),
         new("module", Cost: 3, Disruption: 1), new("guardrail", Cost: 1, Disruption: 0)],
        [new("instance-a", 7, [["resource-a"], ["resource-b"], ["module"], ["guardrail"]]),
         new("instance-b", 5, [["resource-b"], ["module"]])]);

    private static PortfolioPrerequisiteReceipt Receipt(Fixture fixture) => new(fixture.Pin, Now.AddMinutes(-30),
        Now.AddMinutes(30), fixture.Graph.Actions.SelectMany(action => new[] {
            RemediationPrerequisite.Region, RemediationPrerequisite.Sku, RemediationPrerequisite.Quota, RemediationPrerequisite.Policy,
        }.Select(requirement => new RemediationPrerequisiteCheck(action.Id, requirement,
            RemediationPrerequisiteState.Met, $"fixture-{action.Id}-{requirement}"))).ToArray());

    private static PortfolioOptionsComparison Compare(Fixture fixture, PortfolioPrerequisiteReceipt receipt) =>
        RemediationPortfolioOptionComparison.Compare(fixture.Pin, fixture.Graph, fixture.Request, Options, receipt, Now)!;

    [Fact]
    public void Verified_shared_module_preference_breaks_an_objective_tie()
    {
        var fixture = new Fixture(
            [new("resource-a", Cost: 3, Disruption: 2), new("resource-b", Cost: 3, Disruption: 2), new("module", Cost: 3, Disruption: 2)],
            [new("instance-a", 7, [["resource-a"], ["resource-b"], ["module"]]),
             new("instance-b", 5, [["resource-b"], ["module"]])]);
        PortfolioOption[] tied =
        [
            new("alpha-resource", RemediationCausalLayer.Resource, ["resource-a", "resource-b"]),
            new("zzz-module", RemediationCausalLayer.SharedModule, ["module"]),
        ];
        var proof = Receipt(fixture);
        var without = RemediationPortfolioOptionComparison.Compare(fixture.Pin, fixture.Graph, fixture.Request, tied, proof, Now)!;
        var withPreference = RemediationPortfolioOptionComparison.Compare(
            fixture.Pin, fixture.Graph, fixture.Request, tied, proof, Now, new VerifiedSharedModulePreference("zzz-module"))!;

        Assert.Equal(12, without.BestReadyOption!.Plan!.ModeledCoveragePoints);
        Assert.Equal("alpha-resource", without.BestReadyOption.OptionId);
        Assert.Equal("zzz-module", withPreference.BestReadyOption!.OptionId);
    }
}
