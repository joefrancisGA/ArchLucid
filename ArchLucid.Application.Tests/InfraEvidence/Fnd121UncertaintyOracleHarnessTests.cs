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
            string id = caseRow.GetProperty("id").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");
            JsonElement planning = caseRow.GetProperty("planning");
            JsonElement rollout = caseRow.GetProperty("rollout");

            long disruptionLimit = planning.GetProperty("disruptionLimit").GetInt64();
            var f = FixtureForAB(disruptionLimit);
            Service[] policies = ParsePolicies(caseRow, f);
            Rollout full = ParseRollout(rollout);

            var baseRequest = Create(f, [full], policies: policies);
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
                Assert.Contains(Assert.Single(result.Rollouts).Exclusions, row => row.Reason == reason);
            }
        }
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
                null,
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
        JsonElement stage = rollout.GetProperty("stage");
        Scenario world = new(
            scenarioElement.GetProperty("id").GetString()!,
            scenarioElement.GetProperty("reviewId").GetString()!,
            scenarioElement.GetProperty("services").EnumerateArray().Select(OracleServiceRow).ToArray(),
            scenarioElement.TryGetProperty("outages", out JsonElement outages)
                ? outages.EnumerateArray().Select(OracleOutageRow).ToArray()
                : [],
            []);

        return new(
            rollout.GetProperty("id").GetString()!,
            Enum.Parse<RolloutKind>(rollout.GetProperty("kind").GetString()!, ignoreCase: true),
            [new("deploy",
                Window(stage.GetProperty("fromSeconds").GetInt32(), stage.GetProperty("toSeconds").GetInt32()),
                stage.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray())],
            [],
            [world]);
    }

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