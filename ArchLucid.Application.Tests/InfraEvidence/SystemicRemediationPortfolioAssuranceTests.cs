using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

using static ArchLucid.Application.Tests.InfraEvidence.RemediationPortfolioOptimizationTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SystemicRemediationPortfolioAssuranceTests
{
    [Theory]
    [InlineData("shared-rollout")]
    [InlineData("nested-lineage")]
    [InlineData("runtime-drift")]
    public void Existing_optimizer_matches_the_independently_reviewed_systemic_portfolio(string world)
    {
        using JsonDocument fixtures = Read("systemic-worlds.json");
        using JsonDocument inputs = Read("optimizer-inputs.json");
        JsonElement reviewed = fixtures.RootElement.GetProperty("worlds").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == world).GetProperty("expectedPlan");
        JsonElement input = inputs.RootElement.EnumerateArray()
            .Single(row => row.GetProperty("worldId").GetString() == world);

        JsonElement[] actions = input.GetProperty("actions").EnumerateArray().ToArray();
        ActionCase[] options = actions.Select(action => new ActionCase(
            action.GetProperty("id").GetString()!,
            Cost: action.GetProperty("cost").GetInt64(),
            Disruption: action.GetProperty("disruption").GetInt64(),
            Eligible: action.GetProperty("eligible").GetBoolean())).ToArray();

        // Reviewed action projections carry unique scenario identities even when multiple findings
        // describe an instance. Give the actual optimizer one clause per action/instance.
        ScenarioCase[] scenarios = input.GetProperty("weights").EnumerateObject()
            .Select(weight => new ScenarioCase(weight.Name, weight.Value.GetInt64(),
                actions.Where(action => Strings(action.GetProperty("coverage")).Contains(weight.Name, StringComparer.Ordinal))
                    .Select(action => new[] { action.GetProperty("id").GetString()! }).ToArray()))
            .Where(scenario => scenario.Clauses.Length > 0)
            .ToArray();

        JsonElement limits = input.GetProperty("limits");
        var fixture = new Fixture(options, scenarios,
            budget: limits.GetProperty("cost").GetInt64(), disruption: limits.GetProperty("disruption").GetInt64());
        PortfolioOptimizationResult result = fixture.Run();

        Assert.Equal(PortfolioOptimizationStatus.Optimal, result.Status);
        var plan = Assert.IsType<PortfolioAdvisoryPlan>(result.BestFeasiblePlan);
        Assert.Equal(Strings(reviewed.GetProperty("selected")), plan.SelectedActionIds);
        Assert.Equal(Strings(reviewed.GetProperty("coveredInstances")), plan.CoveredScenarioIds);
        Assert.Equal(reviewed.GetProperty("benefit").GetInt64(), plan.ModeledCoveragePoints);
        Assert.InRange(plan.Usage.Disruption, 0, limits.GetProperty("disruption").GetInt64());

        if (world == "shared-rollout")
        {
            // Both cheaper tie-break winners are invalid for different reasons.
            var unsupported = fixture.Run(fixture.Request with { MandatoryActionIds = ["bulk-breaks-override"] });
            var exceedsDisruption = fixture.Run(fixture.Request with { MandatoryActionIds = ["disruptive-quick-fix"] });
            Assert.Equal(PortfolioOptimizationStatus.GraphUnavailable, unsupported.Status);
            Assert.Equal(PortfolioOptimizationStatus.Infeasible, exceedsDisruption.Status);
            Assert.Null(unsupported.BestFeasiblePlan);
            Assert.Null(exceedsDisruption.BestFeasiblePlan);
        }
    }

    private static string[] Strings(JsonElement array) =>
        array.EnumerateArray().Select(value => value.GetString()!).ToArray();

    private static JsonDocument Read(string filename)
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string file = Path.Combine(dir.FullName, "tests", "assurance", "fnd145", filename);
            if (File.Exists(file))
                return JsonDocument.Parse(File.ReadAllBytes(file));
        }

        throw new FileNotFoundException("FND-145's reviewed fixture was not found.", filename);
    }
}
