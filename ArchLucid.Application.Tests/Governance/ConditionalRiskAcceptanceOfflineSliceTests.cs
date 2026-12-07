using System.Text.Json;

using ArchLucid.Application.Governance;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceOfflineSliceTests
{
    [Fact]
    public void Fnd138_condition_validity_matches_pinned_fnd140_oracle_states()
    {
        using JsonDocument suite = JsonDocument.Parse(File.ReadAllText(LocateFixture()));
        foreach (JsonElement world in suite.RootElement.GetProperty("worlds").EnumerateArray())
        {
            string worldId = world.GetProperty("id").GetString()!;
            string[] worldScope = ReadTokens(world.GetProperty("scope"));
            HashSet<string> approvers = new(ReadTokens(world.GetProperty("authorizedApprovers")), StringComparer.Ordinal);
            Dictionary<string, ConditionalRiskAcceptanceConditionValidity.Approval> approvals =
                world.GetProperty("approvals").EnumerateArray().ToDictionary(
                    row => row.GetProperty("id").GetString()!,
                    row => MapApproval(row),
                    StringComparer.Ordinal);

            HashSet<string> previouslyOpen = new(StringComparer.Ordinal);
            foreach (JsonElement checkpoint in world.GetProperty("checkpoints").EnumerateArray())
            {
                int at = checkpoint.GetProperty("at").GetInt32();
                JsonElement facts = checkpoint.GetProperty("facts");
                JsonElement expected = checkpoint.GetProperty("expected");
                List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps = new();

                foreach ((string acceptanceId, ConditionalRiskAcceptanceConditionValidity.Approval approval) in approvals)
                {
                    string finding = world.GetProperty("approvals").EnumerateArray()
                        .Single(row => row.GetProperty("id").GetString() == acceptanceId)
                        .GetProperty("finding").GetString()!;
                    ConditionalRiskAcceptanceConditionValidity.ObservedEvidence evidence =
                        MapEvidence(facts.GetProperty(finding));
                    ConditionalRiskAcceptanceConditionValidity.Outcome outcome =
                        ConditionalRiskAcceptanceConditionValidity.Evaluate(
                            worldScope, approvers, approval, evidence, at);
                    string wire = ConditionalRiskAcceptanceConditionValidity.ToWire(outcome);
                    string expectedState = expected.GetProperty("states").GetProperty(acceptanceId).GetString()!;
                    Assert.True(
                        wire == expectedState,
                        $"{worldId}/{acceptanceId} at {at}: expected {expectedState}, got {wire}");
                    steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(acceptanceId, outcome));
                }

                ConditionalRiskAcceptanceReconsiderationPreview.Preview preview =
                    ConditionalRiskAcceptanceReconsiderationPreview.Project(steps, previouslyOpen);
                Assert.Equal(
                    ReadTokens(expected.GetProperty("reviews")).OrderBy(x => x, StringComparer.Ordinal),
                    preview.OpenReviews);
                Assert.Equal(
                    ReadTokens(expected.GetProperty("notices")).OrderBy(x => x, StringComparer.Ordinal),
                    preview.NoticeIntents);
                previouslyOpen = new HashSet<string>(preview.OpenReviewSet, StringComparer.Ordinal);
            }
        }
    }

    [Fact]
    public void Fnd137_selector_includes_expiry_policy_surface_and_incomplete_lineage()
    {
        ConditionalRiskAcceptanceRevalidationSelector.Binding[] bindings =
        [
            new("primary", "finding-a", "control-a", "resource-a", ["edge-a"], ExpiresAtTick: 10, PolicyRevision: "p1"),
            new("unaffected", "finding-b", "control-b", "resource-b", ["edge-b"], ExpiresAtTick: 10, PolicyRevision: "p1"),
        ];

        Assert.Equal(
            ["primary"],
            ConditionalRiskAcceptanceRevalidationSelector.Select(
                bindings,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    TouchedFindings: ["finding-a"],
                    TouchedControls: [],
                    TouchedResources: [],
                    TouchedSurfaceTokens: [],
                    CurrentPolicyRevision: "p1",
                    AtTick: 4,
                    IncompleteLineage: false)));

        Assert.Equal(
            ["primary"],
            ConditionalRiskAcceptanceRevalidationSelector.Select(
                bindings,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [], ["edge-a"], "p1", AtTick: 4, IncompleteLineage: false)));

        Assert.Equal(
            ["primary", "unaffected"],
            ConditionalRiskAcceptanceRevalidationSelector.Select(
                bindings,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [], [], "p1", AtTick: 10, IncompleteLineage: false)));

        Assert.Equal(
            ["primary", "unaffected"],
            ConditionalRiskAcceptanceRevalidationSelector.Select(
                bindings,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [], [], "p2", AtTick: 4, IncompleteLineage: false)));

        Assert.Equal(
            ["primary", "unaffected"],
            ConditionalRiskAcceptanceRevalidationSelector.Select(
                bindings,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [], [], "p1", AtTick: 4, IncompleteLineage: true)));
    }

    [Fact]
    public void Fnd139_preview_emits_notice_intent_only_when_review_newly_opens()
    {
        ConditionalRiskAcceptanceReconsiderationPreview.Preview first =
            ConditionalRiskAcceptanceReconsiderationPreview.Project(
                [
                    new("primary", ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired),
                    new("unaffected", ConditionalRiskAcceptanceConditionValidity.Outcome.Covered),
                ],
                previouslyOpenReviews: new HashSet<string>(StringComparer.Ordinal));
        Assert.Equal(["primary"], first.OpenReviews);
        Assert.Equal(["primary"], first.NoticeIntents);

        ConditionalRiskAcceptanceReconsiderationPreview.Preview second =
            ConditionalRiskAcceptanceReconsiderationPreview.Project(
                [
                    new("primary", ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired),
                    new("unaffected", ConditionalRiskAcceptanceConditionValidity.Outcome.Covered),
                ],
                first.OpenReviewSet);
        Assert.Equal(["primary"], second.OpenReviews);
        Assert.Empty(second.NoticeIntents);
    }

    private static ConditionalRiskAcceptanceConditionValidity.Approval MapApproval(JsonElement row)
    {
        JsonElement? conditionsElement = row.TryGetProperty("conditions", out JsonElement raw) && raw.ValueKind != JsonValueKind.Null
            ? raw
            : null;
        ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? conditions = null;

        if (conditionsElement is { } conditionsJson)
        {
            conditions = new ConditionalRiskAcceptanceConditionValidity.ApprovedConditions(
                ReadTokens(conditionsJson.GetProperty("surface")),
                conditionsJson.GetProperty("baselineRisk").GetInt32(),
                conditionsJson.GetProperty("materialIncrease").GetInt32(),
                conditionsJson.GetProperty("controlRequired").GetBoolean());
        }

        return new ConditionalRiskAcceptanceConditionValidity.Approval(
            ReadTokens(row.GetProperty("scope")),
            row.GetProperty("approver").GetString()!,
            row.GetProperty("approvedAt").GetInt32(),
            row.GetProperty("expiresAt").GetInt32(),
            conditions);
    }

    private static ConditionalRiskAcceptanceConditionValidity.ObservedEvidence MapEvidence(JsonElement fact)
    {
        int? validUntil = fact.TryGetProperty("controlValidUntil", out JsonElement until)
            ? until.GetInt32()
            : null;
        bool[] control = fact.GetProperty("control").EnumerateArray().Select(item => item.GetBoolean()).ToArray();
        return new ConditionalRiskAcceptanceConditionValidity.ObservedEvidence(
            ReadTokens(fact.GetProperty("surface")),
            fact.GetProperty("risk").GetInt32(),
            control,
            validUntil);
    }

    private static string[] ReadTokens(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToArray();

    private static string LocateFixture()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "tests", "assurance", "fnd140", "waiver-worlds.json");
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new FileNotFoundException("FND-140 waiver-worlds fixture is absent.");
    }
}
