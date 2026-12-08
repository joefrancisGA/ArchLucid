using System.Text.Json;

using ArchLucid.Application.Governance;

namespace ArchLucid.Application.Assurance.Fnd140;

/// <summary>
/// Live product receipt entry for FND-138 condition validity + FND-139 reconsideration preview.
/// </summary>
public static class ConditionalRiskAcceptanceProductReceiptEvaluator
{
    public static JsonElement EvaluateRequest(JsonElement request, string expectedProduct)
    {
        ValidateHeader(request, expectedProduct);
        List<JsonElement> worlds = request.GetProperty("worlds").EnumerateArray().ToList();
        string mode = request.GetProperty("mode").GetString()!;
        bool incremental = string.Equals(mode, "incremental", StringComparison.Ordinal);

        List<Dictionary<string, object?>> worldReceipts = new();
        foreach (JsonElement world in worlds)
        {
            worldReceipts.Add(EvaluateWorld(world, incremental));
        }

        Dictionary<string, object?> receipt = new(StringComparer.Ordinal)
        {
            ["schemaVersion"] = request.GetProperty("schemaVersion").GetInt32(),
            ["scope"] = request.GetProperty("scope").GetString(),
            ["suiteSha256"] = request.GetProperty("suiteSha256").GetString(),
            ["releaseSha"] = request.GetProperty("releaseSha").GetString(),
            ["product"] = request.GetProperty("product").GetString(),
            ["mode"] = mode,
            ["worlds"] = worldReceipts,
        };

        return JsonSerializer.SerializeToElement(receipt, JsonSerializerOptions);
    }

    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = null,
        DictionaryKeyPolicy = null,
    };

    private static void ValidateHeader(JsonElement request, string expectedProduct)
    {
        if (request.GetProperty("schemaVersion").GetInt32() != 1)
            throw new InvalidOperationException("Unsupported schemaVersion.");

        if (!string.Equals(request.GetProperty("scope").GetString(), "fnd140-synthetic-risk-acceptance", StringComparison.Ordinal))
            throw new InvalidOperationException("Wrong synthetic scope.");

        if (!string.Equals(request.GetProperty("product").GetString(), expectedProduct, StringComparison.Ordinal))
            throw new InvalidOperationException("Product label mismatch.");

        string mode = request.GetProperty("mode").GetString()!;
        if (!string.Equals(mode, "full", StringComparison.Ordinal) && !string.Equals(mode, "incremental", StringComparison.Ordinal))
            throw new InvalidOperationException("Unsupported mode.");
    }

    private static Dictionary<string, object?> EvaluateWorld(JsonElement world, bool incremental)
    {
        string worldId = world.GetProperty("id").GetString()!;
        string[] worldScope = ReadTokens(world.GetProperty("scope"));
        HashSet<string> approvers = new(ReadTokens(world.GetProperty("authorizedApprovers")), StringComparer.Ordinal);
        JsonElement[] approvals = world.GetProperty("approvals").EnumerateArray().ToArray();
        Dictionary<string, string> approvalDigests = approvals.ToDictionary(
            row => row.GetProperty("id").GetString()!,
            row => Fnd140CanonicalJson.Sha256Hex(row),
            StringComparer.Ordinal);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings =
            Fnd140SyntheticBindings.FromWorld(world);
        Dictionary<string, JsonElement> facts = new(StringComparer.Ordinal);
        Dictionary<string, JsonElement> previousFacts = new(StringComparer.Ordinal);
        Dictionary<string, DecisionRow> cache = new(StringComparer.Ordinal);
        HashSet<string> previouslyOpen = new(StringComparer.Ordinal);
        List<Dictionary<string, object?>> checkpoints = new();

        foreach (JsonElement frame in world.GetProperty("checkpoints").EnumerateArray())
        {
            int at = frame.GetProperty("at").GetInt32();
            Dictionary<string, JsonElement> factChanges = new(StringComparer.Ordinal);
            HashSet<string> selectedAcceptances;

            if (incremental)
            {
                if (frame.TryGetProperty("changes", out JsonElement changes))
                {
                    foreach (JsonProperty change in changes.EnumerateObject())
                    {
                        factChanges[change.Name] = change.Value;
                        facts[change.Name] = change.Value;
                    }
                }

                ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changeSet =
                    Fnd140SyntheticBindings.FromFactChanges(at, previousFacts, factChanges);
                selectedAcceptances = new HashSet<string>(
                    ConditionalRiskAcceptanceRevalidationSelector.Select(bindings, changeSet),
                    StringComparer.Ordinal);
                previousFacts = facts.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal);
            }
            else
            {
                facts.Clear();
                foreach (JsonProperty fact in frame.GetProperty("facts").EnumerateObject())
                    facts[fact.Name] = fact.Value;

                selectedAcceptances = new HashSet<string>(
                    approvals.Select(row => row.GetProperty("id").GetString()!),
                    StringComparer.Ordinal);
            }

            List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps = new();
            Dictionary<string, DecisionRow> decisions = new(StringComparer.Ordinal);
            foreach (JsonElement approvalRow in approvals)
            {
                string approvalId = approvalRow.GetProperty("id").GetString()!;
                string finding = approvalRow.GetProperty("finding").GetString()!;
                if (!facts.TryGetValue(finding, out JsonElement fact))
                    throw new InvalidOperationException($"{worldId}/{approvalId} at {at}: missing finding facts.");

                ConditionalRiskAcceptanceConditionValidity.Approval approval = MapApproval(approvalRow);
                ConditionalRiskAcceptanceConditionValidity.ObservedEvidence evidence = MapEvidence(fact);
                string severity = fact.GetProperty("severity").GetString()!;
                DecisionRow decision;

                if (incremental
                    && cache.TryGetValue(approvalId, out DecisionRow? cached)
                    && cached is not null
                    && !selectedAcceptances.Contains(approvalId))
                {
                    decision = cached with { Severity = severity };
                }
                else
                {
                    ConditionalRiskAcceptanceConditionValidity.Outcome outcome =
                        ConditionalRiskAcceptanceConditionValidity.Evaluate(worldScope, approvers, approval, evidence, at);
                    string wire = ConditionalRiskAcceptanceConditionValidity.ToWire(outcome);
                    decision = new DecisionRow(
                        wire,
                        wire == "covered",
                        severity,
                        approvalDigests[approvalId]);
                    cache[approvalId] = decision;
                }

                decisions[approvalId] = decision;
                steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(
                    approvalId,
                    WireToOutcome(decision.State)));
            }

            ConditionalRiskAcceptanceReconsiderationPreview.Preview preview =
                ConditionalRiskAcceptanceReconsiderationPreview.Project(steps, previouslyOpen);
            previouslyOpen = new HashSet<string>(preview.OpenReviewSet, StringComparer.Ordinal);

            Dictionary<string, object?> decisionPayload = decisions.ToDictionary(
                pair => pair.Key,
                pair => (object?)new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["state"] = pair.Value.State,
                    ["suppressed"] = pair.Value.Suppressed,
                    ["severity"] = pair.Value.Severity,
                    ["approvalSha256"] = pair.Value.ApprovalSha256,
                },
                StringComparer.Ordinal);

            checkpoints.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["at"] = at,
                ["decisions"] = decisionPayload,
                ["reviews"] = preview.OpenReviews.ToList(),
                ["notices"] = preview.NoticeIntents.ToList(),
            });
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["worldId"] = worldId,
            ["checkpoints"] = checkpoints,
        };
    }

    private static ConditionalRiskAcceptanceConditionValidity.Outcome WireToOutcome(string wire) => wire switch
    {
        "covered" => ConditionalRiskAcceptanceConditionValidity.Outcome.Covered,
        "review-required" => ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired,
        "evidence-insufficient" => ConditionalRiskAcceptanceConditionValidity.Outcome.EvidenceInsufficient,
        "expired" => ConditionalRiskAcceptanceConditionValidity.Outcome.Expired,
        "legacy-unverified" => ConditionalRiskAcceptanceConditionValidity.Outcome.LegacyUnverified,
        "unauthorized" => ConditionalRiskAcceptanceConditionValidity.Outcome.Unauthorized,
        "out-of-scope" => ConditionalRiskAcceptanceConditionValidity.Outcome.OutOfScope,
        _ => throw new InvalidOperationException($"Unknown wire state {wire}."),
    };

    private static ConditionalRiskAcceptanceConditionValidity.Approval MapApproval(JsonElement row)
    {
        ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? conditions = null;
        if (row.TryGetProperty("conditions", out JsonElement raw) && raw.ValueKind != JsonValueKind.Null)
        {
            conditions = new ConditionalRiskAcceptanceConditionValidity.ApprovedConditions(
                ReadTokens(raw.GetProperty("surface")),
                raw.GetProperty("baselineRisk").GetInt32(),
                raw.GetProperty("materialIncrease").GetInt32(),
                raw.GetProperty("controlRequired").GetBoolean());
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

    private sealed record DecisionRow(string State, bool Suppressed, string Severity, string ApprovalSha256);
}