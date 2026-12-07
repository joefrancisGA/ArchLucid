using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Tests.OperationalDependencies;

/// <summary>
/// FND-120 JSON oracle harness: independently authored cases pin deterministic
/// <see cref="OperationalSafetyPolicyEvaluator"/> outcomes beyond the signed-attestation path.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd120PolicyOracleHarnessTests
{
    [Fact]
    public async Task Pinned_policy_evaluator_oracle_matches_Evaluate_outcomes()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        JsonElement root = document.RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());

        DateTimeOffset anchor = root.GetProperty("anchorUtc").GetDateTimeOffset();
        JsonElement defaultScope = root.GetProperty("defaultScope");
        string serviceId = root.GetProperty("serviceId").GetString()!;
        OperationalDependencyScope scope = ParseScope(defaultScope);

        foreach (JsonElement caseRow in root.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            OperationalDependencyScope caseScope = caseRow.TryGetProperty("contextScope", out JsonElement scopeOverride)
                ? ParseScope(scopeOverride)
                : scope;

            PinnedOperationalSafetyPolicy pin = OperationalSafetyPolicyRules.Resolve(
                scope,
                serviceId,
                ParseLayer(caseRow, "project", anchor),
                ParseLayer(caseRow, "service", anchor));

            OperationalContinuityContext context = new(
                caseScope,
                new(OperationalDependencySource.ArchitectureGraph, Guid.NewGuid(), "1", anchor.UtcDateTime),
                serviceId,
                "staging",
                anchor,
                anchor.AddHours(1));

            OperationalContinuityScenarioResult? scenario = caseRow.TryGetProperty("scenario", out JsonElement scenarioElement)
                && scenarioElement.ValueKind != JsonValueKind.Null
                ? ParseScenario(scenarioElement, serviceId)
                : null;

            bool modeledScopeComplete = caseRow.GetProperty("modeledScopeComplete").GetBoolean();
            OperationalSafetyPlanningFacts? facts = caseRow.TryGetProperty("facts", out JsonElement factsElement)
                && factsElement.ValueKind != JsonValueKind.Null
                ? ParseFacts(factsElement, anchor)
                : null;

            OperationalSafetyPolicyAssessment assessment = OperationalSafetyPolicyEvaluator.Evaluate(
                pin,
                context,
                scenario,
                modeledScopeComplete,
                facts);

            JsonElement expect = caseRow.GetProperty("expect");
            OperationalSafetyVerdict expectedVerdict = ParseEnum<OperationalSafetyVerdict>(
                expect.GetProperty("verdict").GetString()!);

            Assert.Equal(expectedVerdict, assessment.Verdict);
            Assert.False(assessment.AuthorizesExecution, $"Case '{id}' must never authorize execution.");

            AssertRuleStates(assessment, expect.GetProperty("violatedRules"), OperationalSafetyRuleState.Violated, id);
            AssertRuleStates(assessment, expect.GetProperty("unknownRules"), OperationalSafetyRuleState.Unknown, id);
        }
    }

    private static void AssertRuleStates(
        OperationalSafetyPolicyAssessment assessment,
        JsonElement ruleNames,
        OperationalSafetyRuleState expectedState,
        string caseId)
    {
        foreach (JsonElement nameElement in ruleNames.EnumerateArray())
        {
            string rule = nameElement.GetString()!;
            OperationalSafetyRuleResult match = Assert.Single(assessment.Rules, row => row.Rule == rule);
            Assert.Equal(expectedState, match.State);
        }
    }

    private static VersionedOperationalSafetyPolicy? ParseLayer(JsonElement caseRow, string name, DateTimeOffset anchor) =>
        caseRow.TryGetProperty(name, out JsonElement layerElement) && layerElement.ValueKind != JsonValueKind.Null
            ? new(Guid.NewGuid(), ParsePolicy(layerElement, anchor))
            : null;

    private static OperationalSafetyPolicy ParsePolicy(JsonElement policyElement, DateTimeOffset anchor)
    {
        bool? criticalService = ReadOptionalBool(policyElement, "criticalService");
        int? maximumCriticalOutages = ReadOptionalInt(policyElement, "maximumCriticalOutages");
        int? minimumAvailabilityBasisPoints = ReadOptionalInt(policyElement, "minimumAvailabilityBasisPoints");
        int? maximumDowntimeSeconds = ReadOptionalInt(policyElement, "maximumDowntimeSeconds");
        IReadOnlyList<OperationalPolicyWindow>? maintenanceWindows = ReadOptionalWindows(policyElement, "maintenanceWindows", anchor);
        IReadOnlyList<OperationalPolicyWindow>? changeFreezes = ReadOptionalWindows(policyElement, "changeFreezes", anchor);
        OperationalRiskBand? maximumOperationalRisk = ReadOptionalEnum<OperationalRiskBand>(
            policyElement,
            "maximumOperationalRisk");
        int? minimumAvailableOperators = ReadOptionalInt(policyElement, "minimumAvailableOperators");
        bool? requireRollbackEvidence = ReadOptionalBool(policyElement, "requireRollbackEvidence");
        bool? preferStaffedWindow = ReadOptionalBool(policyElement, "preferStaffedWindow");
        bool? preferReversibleChange = ReadOptionalBool(policyElement, "preferReversibleChange");

        return new(
            criticalService,
            maximumCriticalOutages,
            minimumAvailabilityBasisPoints,
            maximumDowntimeSeconds,
            maintenanceWindows,
            changeFreezes,
            maximumOperationalRisk,
            minimumAvailableOperators,
            requireRollbackEvidence,
            preferStaffedWindow,
            preferReversibleChange);
    }

    private static OperationalSafetyPlanningFacts ParseFacts(JsonElement factsElement, DateTimeOffset anchor)
    {
        OperationalPolicyWindow? proposedWindow = factsElement.TryGetProperty("proposedWindow", out JsonElement windowElement)
            ? ParseWindow(windowElement, anchor)
            : null;

        return new(
            proposedWindow,
            ReadOptionalInt(factsElement, "estimatedDowntimeSeconds"),
            ReadOptionalInt(factsElement, "modeledAvailabilityBasisPoints"),
            ReadOptionalEnum<OperationalRiskBand>(factsElement, "knownOperationalRisk"),
            ReadOptionalInt(factsElement, "availableOperators"),
            ReadOptionalBool(factsElement, "verifiedRollbackReadiness"));
    }

    private static OperationalContinuityScenarioResult ParseScenario(JsonElement scenarioElement, string serviceId)
    {
        string criticality = scenarioElement.GetProperty("criticality").GetString()!;
        string change = scenarioElement.GetProperty("change").GetString()!;
        int minimum = scenarioElement.GetProperty("minimumNewCriticalOutages").GetInt32();
        int maximum = scenarioElement.GetProperty("maximumNewCriticalOutages").GetInt32();

        return new(
            [],
            [new(serviceId, "service", criticality, "available", "unknown", change, null)],
            minimum,
            maximum,
            "unknown",
            "not-pinned");
    }

    private static IReadOnlyList<OperationalPolicyWindow>? ReadOptionalWindows(
        JsonElement parent,
        string name,
        DateTimeOffset anchor)
    {
        if (!parent.TryGetProperty(name, out JsonElement windows) || windows.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        List<OperationalPolicyWindow> parsed = [];

        foreach (JsonElement windowElement in windows.EnumerateArray())
        {
            parsed.Add(ParseWindow(windowElement, anchor));
        }

        return parsed;
    }

    private static OperationalPolicyWindow ParseWindow(JsonElement windowElement, DateTimeOffset anchor)
    {
        if (windowElement.TryGetProperty("fromUtc", out JsonElement fromUtc))
        {
            return new(fromUtc.GetDateTimeOffset(), windowElement.GetProperty("toUtc").GetDateTimeOffset());
        }

        int fromHours = windowElement.GetProperty("fromHours").GetInt32();
        int toHours = windowElement.GetProperty("toHours").GetInt32();

        return new(anchor.AddHours(fromHours), anchor.AddHours(toHours));
    }

    private static OperationalDependencyScope ParseScope(JsonElement scopeElement) =>
        new(
            Guid.Parse(scopeElement.GetProperty("tenantId").GetString()!),
            Guid.Parse(scopeElement.GetProperty("workspaceId").GetString()!),
            Guid.Parse(scopeElement.GetProperty("projectId").GetString()!));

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
            ? ParseEnum<TEnum>(value.GetString()!)
            : null;

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: false);

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd120", "policy-evaluator-oracle-cases.json");

            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("FND-120 policy evaluator oracle fixture is absent.");
    }
}