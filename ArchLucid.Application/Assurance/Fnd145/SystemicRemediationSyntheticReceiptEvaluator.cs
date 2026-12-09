using System.Text.Json;

namespace ArchLucid.Application.Assurance.Fnd145;

/// <summary>
/// Test-only FND-145 receipt producer from harness request JSON (no reviewed expected outputs).
/// Mirrors <c>project_candidate</c> in <c>test_evaluate_systemic_remediation.py</c>.
/// </summary>
public static class SystemicRemediationSyntheticReceiptEvaluator
{
    public const string Scope = "fnd145-synthetic-systemic-remediation";

    public static JsonElement EvaluateRequest(JsonElement request, string expectedProduct)
    {
        ValidateHeader(request, expectedProduct);
        List<Dictionary<string, object?>> worlds = [];

        foreach (JsonElement world in request.GetProperty("worlds").EnumerateArray())
        {
            worlds.Add(EvaluateWorld(world));
        }

        Dictionary<string, object?> receipt = new(StringComparer.Ordinal)
        {
            ["schemaVersion"] = request.GetProperty("schemaVersion").GetInt32(),
            ["scope"] = request.GetProperty("scope").GetString(),
            ["suiteSha256"] = request.GetProperty("suiteSha256").GetString(),
            ["releaseSha"] = request.GetProperty("releaseSha").GetString(),
            ["product"] = request.GetProperty("product").GetString(),
            ["worlds"] = worlds,
        };

        return JsonSerializer.SerializeToElement(receipt);
    }

    private static void ValidateHeader(JsonElement request, string expectedProduct)
    {
        if (request.GetProperty("schemaVersion").GetInt32() != 1)
        {
            throw new InvalidOperationException("Unsupported schemaVersion.");
        }

        if (!string.Equals(request.GetProperty("scope").GetString(), Scope, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Wrong synthetic scope.");
        }

        if (!string.Equals(request.GetProperty("product").GetString(), expectedProduct, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Product label mismatch.");
        }
    }

    private static Dictionary<string, object?> EvaluateWorld(JsonElement world)
    {
        string worldScope = world.GetProperty("scope").GetString()!;
        Dictionary<string, Dictionary<string, string>> modules = world.GetProperty("modules").EnumerateArray()
            .ToDictionary(row => row.GetProperty("id").GetString()!, row =>
            {
                Dictionary<string, string> versions = [];
                foreach (JsonProperty property in row.GetProperty("versions").EnumerateObject())
                {
                    versions[property.Name] = property.Value.GetString()!;
                }

                return versions;
            }, StringComparer.Ordinal);

        Dictionary<string, JsonElement> targets = world.GetProperty("instances").EnumerateArray()
            .ToDictionary(row => row.GetProperty("id").GetString()!, row => row, StringComparer.Ordinal);

        Dictionary<string, string> findings = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, JsonElement> entry in targets)
        {
            foreach (JsonElement finding in entry.Value.GetProperty("findings").EnumerateArray())
            {
                string findingId = finding.GetString()!;
                findings[findingId] = entry.Key;
            }
        }

        JsonElement baseFrame = world.GetProperty("checkpoints")[0];
        Dictionary<string, JsonElement> baseObservations = baseFrame.GetProperty("observations").EnumerateObject()
            .ToDictionary(row => row.Name, row => row.Value, StringComparer.Ordinal);

        Dictionary<string, string> attribution = ComputeAttribution(worldScope, modules, targets, baseObservations);
        (List<string> selected, List<string> covered, int benefit) = SelectPlan(world, modules, targets, findings, attribution, baseObservations);

        HashSet<string> verified = [];
        Dictionary<string, string> setbacks = new(StringComparer.Ordinal);
        List<Dictionary<string, object?>> checkpoints = [];

        foreach (JsonElement frame in world.GetProperty("checkpoints").EnumerateArray())
        {
            Dictionary<string, object?> instances = [];

            foreach (KeyValuePair<string, JsonElement> target in targets)
            {
                string id = target.Key;
                JsonElement row = frame.GetProperty("observations").GetProperty(id);
                string cause = attribution[id];
                (string state, List<string> milestones) = ComputeInstanceState(
                    worldScope,
                    modules,
                    targets,
                    baseObservations,
                    verified,
                    setbacks,
                    frame,
                    id,
                    row,
                    cause);

                instances[id] = new Dictionary<string, object?>
                {
                    ["state"] = state,
                    ["milestones"] = milestones,
                };
            }

            checkpoints.Add(new Dictionary<string, object?>
            {
                ["at"] = frame.GetProperty("at").GetInt32(),
                ["instances"] = instances,
            });
        }

        return new Dictionary<string, object?>
        {
            ["worldId"] = world.GetProperty("id").GetString(),
            ["attribution"] = attribution,
            ["checkpoints"] = checkpoints,
            ["plan"] = new Dictionary<string, object?>
            {
                ["selected"] = selected,
                ["coveredInstances"] = covered,
                ["benefit"] = benefit,
            },
        };
    }

    private static Dictionary<string, string> ComputeAttribution(
        string worldScope,
        Dictionary<string, Dictionary<string, string>> modules,
        Dictionary<string, JsonElement> targets,
        Dictionary<string, JsonElement> baseObservations)
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, JsonElement> entry in targets)
        {
            string id = entry.Key;
            JsonElement row = baseObservations[id];
            string answer = "unknown";

            if (Observable(worldScope, row))
            {
                if (row.GetProperty("runtime").GetString() == "effective")
                {
                    answer = "none";
                }

                if (row.GetProperty("runtime").GetString() == "exposed"
                    && row.GetProperty("module").GetString() == entry.Value.GetProperty("module").GetString())
                {
                    string moduleId = entry.Value.GetProperty("module").GetString()!;
                    string version = row.GetProperty("version").GetString()!;
                    string configured = row.GetProperty("configured").GetString()!;
                    bool over = row.GetProperty("override").GetBoolean();
                    string declared = modules[moduleId][version];

                    if (configured == "effective" && (over || declared == "effective"))
                    {
                        answer = "runtime";
                    }
                    else if (configured == "exposed" && declared == "exposed" && !over)
                    {
                        answer = moduleId;
                    }
                }
            }

            result[id] = answer;
        }

        return result;
    }

    private static (List<string> Selected, List<string> Covered, int Benefit) SelectPlan(
        JsonElement world,
        Dictionary<string, Dictionary<string, string>> modules,
        Dictionary<string, JsonElement> targets,
        Dictionary<string, string> findings,
        Dictionary<string, string> attribution,
        Dictionary<string, JsonElement> baseObservations)
    {
        Dictionary<string, (JsonElement Action, HashSet<string> Hits)> actions = new(StringComparer.Ordinal);

        foreach (JsonElement opt in world.GetProperty("actions").EnumerateArray())
        {
            HashSet<string> touches = opt.GetProperty("touches").EnumerateArray()
                .Select(row => row.GetString()!)
                .ToHashSet(StringComparer.Ordinal);

            HashSet<string> hits = opt.GetProperty("effects").EnumerateArray()
                .Select(effect => findings[effect.GetString()!])
                .ToHashSet(StringComparer.Ordinal);

            bool protectedTouch = touches.Any(id => targets[id].GetProperty("protected").GetBoolean());
            bool allExposed = hits.All(id => Observable(world.GetProperty("scope").GetString()!, baseObservations[id])
                && baseObservations[id].GetProperty("runtime").GetString() == "exposed");

            string? source = opt.GetProperty("source").ValueKind == JsonValueKind.Null
                ? null
                : opt.GetProperty("source").GetString();

            bool sourceOk = opt.GetProperty("layer").GetString() == "resource"
                || (source is not null && touches.All(id => attribution[id] == source));

            if (!protectedTouch && allExposed && sourceOk && (source is null || modules.ContainsKey(source)))
            {
                actions[opt.GetProperty("id").GetString()!] = (opt, hits);
            }
        }

        List<string> choices = actions.Keys.Order(StringComparer.Ordinal).ToList();
        (int BestScore, int BestCount, List<string> Selected, List<string> Covered) best = (int.MaxValue, int.MaxValue, [], []);
        bool hasBest = false;

        int limitCost = world.GetProperty("limits").GetProperty("cost").GetInt32();
        int limitDisruption = world.GetProperty("limits").GetProperty("disruption").GetInt32();

        for (int mask = 0; mask < 1 << choices.Count; mask++)
        {
            List<string> ids = [];
            int cost = 0;
            int disruption = 0;

            for (int index = 0; index < choices.Count; index++)
            {
                if ((mask & (1 << index)) == 0)
                {
                    continue;
                }

                ids.Add(choices[index]);
                JsonElement action = actions[choices[index]].Action;
                cost += action.GetProperty("cost").GetInt32();
                disruption += action.GetProperty("disruption").GetInt32();
            }

            if (cost > limitCost || disruption > limitDisruption)
            {
                continue;
            }

            HashSet<string> effects = ids.SelectMany(id => actions[id].Hits).ToHashSet(StringComparer.Ordinal);
            int score = effects.Sum(id => targets[id].GetProperty("weight").GetInt32());
            (int, int, List<string>, List<string>) candidate = (-score, ids.Count, ids.Order(StringComparer.Ordinal).ToList(), effects.Order(StringComparer.Ordinal).ToList());

            if (!hasBest || candidate.CompareTo(best) < 0)
            {
                best = candidate;
                hasBest = true;
            }
        }

        if (!hasBest)
        {
            return ([], [], 0);
        }

        return (best.Selected, best.Covered, -best.BestScore);
    }

    private static (string State, List<string> Milestones) ComputeInstanceState(
        string worldScope,
        Dictionary<string, Dictionary<string, string>> modules,
        Dictionary<string, JsonElement> targets,
        Dictionary<string, JsonElement> baseObservations,
        HashSet<string> verified,
        Dictionary<string, string> setbacks,
        JsonElement frame,
        string id,
        JsonElement row,
        string cause)
    {
        int count = 0;
        string? sourceFix = frame.GetProperty("corrected").TryGetProperty(cause, out JsonElement corrected)
            ? corrected.GetString()
            : null;

        if (sourceFix is not null && modules.TryGetValue(cause, out Dictionary<string, string>? versions)
            && versions.TryGetValue(sourceFix, out string? correctedControl) && correctedControl == "effective")
        {
            count = 1;

            if (frame.GetProperty("approved").TryGetProperty(cause, out JsonElement approved)
                && approved.GetString() == sourceFix)
            {
                count = 2;

                JsonElement target = targets[id];
                if (row.GetProperty("scope").GetString() == worldScope
                    && row.GetProperty("module").GetString() == target.GetProperty("module").GetString()
                    && row.GetProperty("module").GetString() == cause
                    && row.GetProperty("version").GetString() == sourceFix
                    && row.GetProperty("configured").GetString() == "effective")
                {
                    count = 3;

                    if (Current(worldScope, row) == "effective")
                    {
                        count = 4;
                    }
                }
            }
        }

        List<string> milestones =
        [
            "source-corrected",
            "plan-approved",
            "deployed-corrected",
            "runtime-effective",
            "recurrence-prevented",
        ];

        List<string> activeMilestones = milestones.Take(count).ToList();
        string state = "pending";

        if (count == 4)
        {
            state = "effective";
            verified.Add(id);

            if (setbacks.TryGetValue(id, out string? priorGeneration)
                && row.TryGetProperty("guard", out JsonElement guard)
                && guard.ValueKind != JsonValueKind.Null
                && row.GetProperty("generation").GetString() != priorGeneration
                && guard.GetProperty("generation").GetString() == row.GetProperty("generation").GetString()
                && guard.GetProperty("rejectedVersion").GetString() == baseObservations[id].GetProperty("version").GetString()
                && guard.GetProperty("at").GetInt32() == frame.GetProperty("at").GetInt32())
            {
                state = "recurrence-prevented";
                activeMilestones.Add("recurrence-prevented");
            }
        }
        else if (Observable(worldScope, row) && row.GetProperty("runtime").GetString() == "exposed")
        {
            state = verified.Contains(id) ? "regressed" : "open";

            if (state == "regressed")
            {
                setbacks[id] = row.GetProperty("generation").GetString()!;
            }
        }
        else if (baseObservations[id].GetProperty("runtime").GetString() == "none"
            && Observable(worldScope, row)
            && row.GetProperty("runtime").GetString() == "effective")
        {
            state = "unaffected";
        }

        return (state, activeMilestones);
    }

    private static bool Observable(string worldScope, JsonElement observation) =>
        worldScope == observation.GetProperty("scope").GetString()
        && observation.GetProperty("generation").GetString() == observation.GetProperty("observedGeneration").GetString();

    private static string Current(string worldScope, JsonElement row) =>
        Observable(worldScope, row) ? row.GetProperty("runtime").GetString()! : "unknown";
}