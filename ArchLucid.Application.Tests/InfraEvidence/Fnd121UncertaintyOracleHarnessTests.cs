using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;
using static ArchLucid.Application.Tests.InfraEvidence.RemediationPortfolioOptimizationTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
/// FND-121 JSON oracle harness: independently authored cases pin <see cref="BoundedRemediationPortfolioOptimizer.OptimizeUnderUncertainty"/>
/// outcomes including pinned FND-120 policy capture from the authorized review model.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class Fnd121UncertaintyOracleHarnessTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Pinned_uncertainty_oracle_matches_optimizer_for_each_authored_case()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd121", "uncertainty-oracle-cases.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            JsonElement expect = caseRow.GetProperty("expect");
            JsonElement planning = caseRow.GetProperty("planning");

            long disruptionLimit = planning.GetProperty("disruptionLimit").GetInt64();
            Fixture f = BuildFixture(caseRow, disruptionLimit);
            Service[] policies = ParsePolicies(caseRow, f);
            Rollout[] rollouts = ParseRollouts(caseRow);

            var baseRequest = Create(f, rollouts, policies: policies);
            var request = baseRequest with
            {
                Planning = baseRequest.Planning with
                {
                    MandatoryActionIds = planning.TryGetProperty("mandatoryActionIds", out JsonElement mandatory)
                        ? mandatory.EnumerateArray().Select(x => x.GetString()!).ToArray()
                        : baseRequest.Planning.MandatoryActionIds,
                    Limits = baseRequest.Planning.Limits with { Disruption = disruptionLimit },
                },
            };

            using CancellationTokenSource cancelled = new();
            if (planning.TryGetProperty("cancelBeforeSolve", out JsonElement stop) && stop.GetBoolean())
            {
                cancelled.Cancel();
            }

            Result result = Run(f, request, cancelled.Token);

            string[] expectedActionIds = expect.GetProperty("recommendedActionIds").EnumerateArray()
                .Select(x => x.GetString()!)
                .ToArray();

            Assert.Equal(Enum.Parse<Verdict>(expect.GetProperty("verdict").GetString()!), result.Verdict);
            Assert.Equal(expect.GetProperty("authorizesExecution").GetBoolean(), result.AuthorizesExecution);
            Assert.Equal(expect.GetProperty("searchComplete").GetBoolean(), result.SearchComplete);
            Assert.Equal(expectedActionIds, result.Recommended?.Portfolio.Plan.SelectedActionIds ?? []);

            if (expect.TryGetProperty("recommendedRolloutId", out JsonElement rolloutId))
            {
                Assert.Equal(rolloutId.GetString(), result.Recommended!.RolloutId);
            }

            if (expect.TryGetProperty("rolloutVerdicts", out JsonElement rolloutVerdicts))
            {
                foreach (JsonProperty pair in rolloutVerdicts.EnumerateObject())
                {
                    RolloutResult rolloutResult = Assert.Single(result.Rollouts, row => row.RolloutId == pair.Name);
                    Assert.Equal(Enum.Parse<Verdict>(pair.Value.GetString()!), rolloutResult.Verdict);
                }
            }

            if (expect.TryGetProperty("exclusionReasonOnRollout", out JsonElement exclusionByRollout))
            {
                foreach (JsonProperty pair in exclusionByRollout.EnumerateObject())
                {
                    RolloutResult rolloutResult = Assert.Single(result.Rollouts, row => row.RolloutId == pair.Name);
                    Assert.Contains(rolloutResult.Exclusions, row => row.Reason == pair.Value.GetString());
                }
            }

            if (expect.TryGetProperty("requiredDiscoveryReason", out JsonElement discoveryReason))
            {
                string reason = discoveryReason.GetString()!;
                Assert.Contains(result.Rollouts.SelectMany(row => row.RequiredDiscovery), row => row.Reason == reason);
            }

            if (expect.TryGetProperty("bindingPolicyReasons", out JsonElement bindingReasons))
            {
                string[] reasons = bindingReasons.EnumerateArray().Select(x => x.GetString()!).ToArray();
                Alternative recommended = Assert.IsType<Alternative>(result.Recommended);
                foreach (string reason in reasons)
                {
                    Assert.Contains(recommended.BindingPolicyConstraints, row => row.Reason == reason);
                }
            }

            if (expect.TryGetProperty("exclusionReason", out JsonElement exclusionReason))
            {
                string reason = exclusionReason.GetString()!;
                Assert.Contains(result.Rollouts.SelectMany(row => row.Exclusions), row => row.Reason == reason);
            }
        }
    }

    private static Rollout[] ParseRollouts(JsonElement caseRow)
    {
        if (caseRow.TryGetProperty("rollouts", out JsonElement rollouts))
        {
            return rollouts.EnumerateArray().Select(ParseRollout).ToArray();
        }

        return [ParseRollout(caseRow.GetProperty("rollout"))];
    }

    private static Fixture BuildFixture(JsonElement caseRow, long disruptionLimit)
    {
        if (!caseRow.TryGetProperty("fixture", out JsonElement fixture) || fixture.ValueKind == JsonValueKind.Null)
        {
            return FixtureForAB(disruptionLimit);
        }

        ActionCase[] actions = fixture.GetProperty("actions").EnumerateArray()
            .Select(row => new ActionCase(row.GetProperty("id").GetString()!))
            .ToArray();
        ScenarioCase[] scenarios = fixture.GetProperty("scenarios").EnumerateArray()
            .Select(row => new ScenarioCase(
                row.GetProperty("id").GetString()!,
                row.GetProperty("points").GetInt64(),
                row.GetProperty("covers").EnumerateArray()
                    .Select(clause => clause.EnumerateArray().Select(cell => cell.GetString()!).ToArray())
                    .ToArray()))
            .ToArray();
        string[] mandatory = fixture.TryGetProperty("mandatory", out JsonElement mandatoryElement)
            ? mandatoryElement.EnumerateArray().Select(x => x.GetString()!).ToArray()
            : [];

        return new(actions, scenarios, mandatory: mandatory, disruption: disruptionLimit);
    }

    private static Service[] ParsePolicies(JsonElement caseRow, Fixture f)
    {
        if (!caseRow.TryGetProperty("policies", out JsonElement policies) || policies.ValueKind == JsonValueKind.Null)
        {
            return [ServiceFor(f, "shared", 2)];
        }

        return policies.EnumerateArray().Select(ParsePolicyRow).ToArray();

        Service ParsePolicyRow(JsonElement row)
        {
            string serviceId = row.GetProperty("serviceId").GetString()!;
            OperationalSafetyPolicy settings = new(
                ReadOptionalBool(row, "criticalService"),
                ReadOptionalInt(row, "maximumCriticalOutages"),
                ReadOptionalInt(row, "minimumAvailabilityBasisPoints"),
                ReadOptionalInt(row, "maximumDowntimeSeconds"),
                ReadOptionalWindows(row, "maintenanceWindows"),
                ReadOptionalWindows(row, "changeFreezes"),
                ReadOptionalEnum<OperationalRiskBand>(row, "maximumOperationalRisk"),
                ReadOptionalInt(row, "minimumAvailableOperators"),
                ReadOptionalBool(row, "requireRollbackEvidence"),
                ReadOptionalBool(row, "preferStaffedWindow"),
                ReadOptionalBool(row, "preferReversibleChange"));

            int outageLimit = settings.MaximumCriticalOutages ?? 1;

            return ServiceFor(f, serviceId, outageLimit, settings);
        }
    }

    private static Rollout ParseRollout(JsonElement rollout)
    {
        JsonElement scenarioElement = rollout.GetProperty("scenario");
        Scenario world = new(
            scenarioElement.GetProperty("id").GetString()!,
            scenarioElement.GetProperty("reviewId").GetString()!,
            scenarioElement.GetProperty("services").EnumerateArray().Select(OracleServiceRow).ToArray(),
            scenarioElement.TryGetProperty("outages", out JsonElement outages)
                ? outages.EnumerateArray().Select(OracleOutageRow).ToArray()
                : [],
            scenarioElement.TryGetProperty("gaps", out JsonElement gaps)
                ? gaps.EnumerateArray().Select(OracleGapRow).ToArray()
                : []);

        IReadOnlyList<Stage> stages = rollout.TryGetProperty("stages", out JsonElement stagesElement)
            ? stagesElement.EnumerateArray().Select(ParseStage).ToArray()
            : [ParseStage(rollout.GetProperty("stage"))];

        string[] required = rollout.TryGetProperty("requiredActionIds", out JsonElement requiredElement)
            ? requiredElement.EnumerateArray().Select(x => x.GetString()!).ToArray()
            : [];

        return new(
            rollout.GetProperty("id").GetString()!,
            Enum.Parse<RolloutKind>(rollout.GetProperty("kind").GetString()!, ignoreCase: true),
            stages,
            required,
            [world]);
    }

    private static Stage ParseStage(JsonElement stage) => new(
        stage.TryGetProperty("id", out JsonElement id) ? id.GetString()! : "deploy",
        Window(stage.GetProperty("fromSeconds").GetInt32(), stage.GetProperty("toSeconds").GetInt32()),
        stage.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray());

    private static Gap OracleGapRow(JsonElement row) => new(
        row.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        row.GetProperty("reason").GetString()!);

    private static Fixture FixtureForAB(long disruption) => new([new("A"), new("B")],
        [new("first", 10, [["A"]]), new("second", 7, [["B"]])], disruption: disruption);

    private static Service ServiceFor(Fixture f, string id, int outageLimit = 1, OperationalSafetyPolicy? settings = null)
    {
        var scope = f.Pin.Binding.Scope.Project;
        OperationalDependencyScope project = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        return new(id, true, OperationalSafetyPolicyRules.Resolve(project, id, null,
            new(new Guid("490d24ea-a64d-4c78-bad3-121000000001"), settings ?? new(MaximumCriticalOutages: outageLimit))));
    }

    private static Request Create(Fixture f, Rollout[] rollouts, long? tighter = null, Service[]? policies = null) =>
        new(f.Request, new(policies ?? [ServiceFor(f, "shared")], rollouts), 32, tighter);

    private static Result Run(Fixture f, Request request, CancellationToken token = default) =>
        new BoundedRemediationPortfolioOptimizer(new TestClock()).OptimizeUnderUncertainty(
            Assert.IsType<Pin>(PinReviewedInput(f.Graph, request)), f.Graph, request, token);

    private static OperationalPolicyWindow Window(int from, int to) => new(Start.AddSeconds(from), Start.AddSeconds(to));

    private static ServiceEvidence OracleServiceRow(JsonElement row) => new(
        row.GetProperty("stageId").GetString()!,
        row.GetProperty("serviceId").GetString()!,
        row.GetProperty("reviewedActionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        row.GetProperty("basisId").GetString()!,
        row.TryGetProperty("availability", out JsonElement availability) ? availability.GetInt32() : null,
        row.TryGetProperty("maximumOperationalRisk", out JsonElement risk)
            ? Enum.Parse<OperationalRiskBand>(risk.GetString()!, ignoreCase: false)
            : null,
        row.TryGetProperty("minimumAvailableOperators", out JsonElement staffing) ? staffing.GetInt32() : null,
        row.TryGetProperty("rollback", out JsonElement rollback) && rollback.ValueKind != JsonValueKind.Null
            ? rollback.GetBoolean()
            : null);

    private static Outage OracleOutageRow(JsonElement row) => new(
        row.GetProperty("serviceId").GetString()!,
        Window(row.GetProperty("fromSeconds").GetInt32(), row.GetProperty("toSeconds").GetInt32()),
        row.GetProperty("triggerActionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        PortfolioEstimateKind.ReviewedEstimate,
        row.GetProperty("basisId").GetString()!);

    private static bool? ReadOptionalBool(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out JsonElement value) && value.ValueKind != JsonValueKind.Null
            ? value.GetBoolean()
            : null;

    private static int? ReadOptionalInt(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out JsonElement value) && value.ValueKind != JsonValueKind.Null
            ? value.GetInt32()
            : null;

    private static TEnum? ReadOptionalEnum<TEnum>(JsonElement parent, string name) where TEnum : struct, Enum =>
        parent.TryGetProperty(name, out JsonElement value) && value.ValueKind != JsonValueKind.Null
            ? Enum.Parse<TEnum>(value.GetString()!, ignoreCase: false)
            : null;

    private static IReadOnlyList<OperationalPolicyWindow>? ReadOptionalWindows(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out JsonElement windows) || windows.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return windows.EnumerateArray()
            .Select(row => new OperationalPolicyWindow(
                Start.AddSeconds(row.GetProperty("fromSeconds").GetInt32()),
                Start.AddSeconds(row.GetProperty("toSeconds").GetInt32())))
            .ToArray();
    }
}