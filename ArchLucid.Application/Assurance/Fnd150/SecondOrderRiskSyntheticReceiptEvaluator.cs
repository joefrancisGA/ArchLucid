using System.Text.Json;

namespace ArchLucid.Application.Assurance.Fnd150;

/// <summary>
/// Test-only FND-150 receipt producer from harness request JSON (input-only incremental/full modes).
/// Mirrors <c>candidate</c> in <c>test_evaluate_second_order_risk.py</c>.
/// </summary>
public static class SecondOrderRiskSyntheticReceiptEvaluator
{
    public const string Scope = "fnd150-synthetic-second-order-risk";

    private sealed record TopologyState(
        bool Complete,
        Dictionary<string, string> States,
        Dictionary<string, List<List<string>>> Requires,
        List<(string Principal, string Target, string Access)> Grants);

    public static JsonElement EvaluateRequest(JsonElement request, string expectedProduct, string expectedMode)
    {
        ValidateHeader(request, expectedProduct, expectedMode);
        bool incremental = string.Equals(expectedMode, "incremental", StringComparison.Ordinal);
        List<Dictionary<string, object?>> worlds = [];

        foreach (JsonElement world in request.GetProperty("worlds").EnumerateArray())
        {
            worlds.Add(EvaluateWorld(world, incremental));
        }

        Dictionary<string, object?> receipt = new(StringComparer.Ordinal)
        {
            ["schemaVersion"] = request.GetProperty("schemaVersion").GetInt32(),
            ["scope"] = request.GetProperty("scope").GetString(),
            ["suiteSha256"] = request.GetProperty("suiteSha256").GetString(),
            ["releaseSha"] = request.GetProperty("releaseSha").GetString(),
            ["product"] = request.GetProperty("product").GetString(),
            ["mode"] = request.GetProperty("mode").GetString(),
            ["worlds"] = worlds,
        };

        return JsonSerializer.SerializeToElement(receipt);
    }

    private static void ValidateHeader(JsonElement request, string expectedProduct, string expectedMode)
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

        if (!string.Equals(request.GetProperty("mode").GetString(), expectedMode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Mode mismatch.");
        }
    }

    private static Dictionary<string, object?> EvaluateWorld(JsonElement world, bool incremental)
    {
        List<string> nodes = world.GetProperty("nodes").EnumerateArray().Select(row => row.GetString()!).ToList();
        List<string> critical = world.GetProperty("critical").EnumerateArray().Select(row => row.GetString()!).ToList();
        int maxOutages = world.GetProperty("maxOutages").GetInt32();
        Dictionary<string, List<string>> faults = new(StringComparer.Ordinal) { ["nominal"] = [] };

        foreach (JsonProperty fault in world.GetProperty("faults").EnumerateObject())
        {
            faults[fault.Name] = fault.Value.EnumerateArray().Select(row => row.GetString()!).ToList();
        }

        Dictionary<string, List<JsonElement>> observedRows = world.GetProperty("frames").EnumerateArray()
            .ToDictionary(frame => frame.GetProperty("id").GetString()!, _ => new List<JsonElement>());

        foreach (JsonElement evidence in world.GetProperty("evidence").EnumerateArray())
        {
            observedRows[evidence.GetProperty("frame").GetString()!].Add(evidence);
        }

        Dictionary<string, Dictionary<string, int>> caches = faults.Keys.ToDictionary(
            key => key,
            _ => new Dictionary<string, int>(StringComparer.Ordinal),
            StringComparer.Ordinal);

        TopologyState old = new(false, new Dictionary<string, string>(StringComparer.Ordinal), new Dictionary<string, List<List<string>>>(StringComparer.Ordinal), []);
        SecondOrderRiskReceiptDeltaCalculator.ImpactSnapshot? baseline = null;
        List<Dictionary<string, object?>> frames = [];

        foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
        {
            TopologyState known;
            HashSet<string> dirty;

            if (!incremental)
            {
                known = ReadTopologyState(frame.GetProperty("state"));
                dirty = nodes.ToHashSet(StringComparer.Ordinal);
            }
            else
            {
                JsonElement patch = frame.GetProperty("patch");
                known = ApplyPatch(old, patch);
                dirty = CollectDirtyNodes(patch, old, known);
            }

            foreach (KeyValuePair<string, List<string>> faultEntry in faults)
            {
                Dictionary<string, int> cache = caches[faultEntry.Key];
                List<string> removed = faultEntry.Value;

                foreach (string node in dirty)
                {
                    cache.Remove(node);
                }

                int Value(string node)
                {
                    if (!cache.TryGetValue(node, out int score))
                    {
                        int own = removed.Contains(node)
                            ? 0
                            : known.States.TryGetValue(node, out string? state)
                                ? state switch
                                {
                                    "available" => 2,
                                    "unknown" => 1,
                                    "unavailable" => 0,
                                    _ => 1,
                                }
                                : 2;

                        List<int> parents = [];

                        if (known.Requires.TryGetValue(node, out List<List<string>>? groups))
                        {
                            foreach (List<string> group in groups)
                            {
                                int groupMax = group.Select(Value).Max();
                                parents.Add(groupMax);
                            }
                        }

                        score = parents.Count == 0 ? own : Math.Min(own, parents.Min());
                        cache[node] = score;
                    }

                    return score;
                }

                foreach (string node in nodes)
                {
                    Value(node);
                }
            }

            Dictionary<string, Dictionary<string, List<string>>> faultRows = new(StringComparer.Ordinal);

            foreach (KeyValuePair<string, Dictionary<string, int>> faultCache in caches)
            {
                string fault = faultCache.Key;
                List<string> down = [];
                List<string> unclear = [];

                foreach (string service in critical.Order(StringComparer.Ordinal))
                {
                    int here = known.Complete ? faultCache.Value[service] : 1;
                    int normal = known.Complete ? caches["nominal"][service] : 1;

                    if (fault != "nominal" && normal == 0)
                    {
                        continue;
                    }

                    if (here == 0 && (fault == "nominal" || normal == 2))
                    {
                        down.Add(service);
                    }
                    else if (here != 2)
                    {
                        unclear.Add(service);
                    }
                }

                faultRows[fault] = new Dictionary<string, List<string>>
                {
                    ["down"] = down,
                    ["unknown"] = unclear,
                };
            }

            SecondOrderRiskReceiptDeltaCalculator.ImpactSnapshot current = BuildImpactSnapshot(known, faultRows);

            if (baseline is null)
            {
                baseline = current;
            }

            Dictionary<string, List<string>> delta =
                SecondOrderRiskReceiptDeltaCalculator.ComputeDelta(baseline, current);

            bool excessive = faultRows.Any(row =>
                row.Value["down"].Count > maxOutages
                && !row.Value["down"].SequenceEqual(baseline.Faults[row.Key].Down)
                && row.Value["down"].Except(baseline.Faults[row.Key].Down).Any());

            bool privilegeRisk = delta["introduced"].Any(item => item.StartsWith("privilege/", StringComparison.Ordinal));
            string forecast;

            if (excessive || privilegeRisk)
            {
                forecast = "block";
            }
            else if (!known.Complete || delta["unresolved"].Count > 0 || faultRows.Values.Any(row => row["unknown"].Count > 0))
            {
                forecast = "hold";
            }
            else
            {
                forecast = "eligible";
            }

            Dictionary<string, HashSet<string>> measured = frame.GetProperty("checks").EnumerateObject()
                .ToDictionary(row => row.Name, _ => new HashSet<string>(StringComparer.Ordinal));

            int at = frame.GetProperty("at").GetInt32();
            int assessedAt = frame.GetProperty("assessedAt").GetInt32();
            string generation = frame.GetProperty("generation").GetString()!;
            string scope = world.GetProperty("scope").GetString()!;
            string frameId = frame.GetProperty("id").GetString()!;

            foreach (JsonElement evidence in observedRows[frameId])
            {
                if (!evidence.GetProperty("authorized").GetBoolean())
                {
                    continue;
                }

                if ((scope, generation) != (evidence.GetProperty("scope").GetString(), evidence.GetProperty("generation").GetString()))
                {
                    continue;
                }

                int evidenceAt = evidence.GetProperty("at").GetInt32();

                if (evidenceAt < Math.Max(at, assessedAt - 2) || evidenceAt > assessedAt)
                {
                    continue;
                }

                measured[evidence.GetProperty("check").GetString()!].Add(evidence.GetProperty("result").GetString()!);
            }

            Dictionary<string, string> observed = measured.ToDictionary(
                row => row.Key,
                row => row.Value.Count == 1 ? row.Value.First() : "unknown",
                StringComparer.Ordinal);

            string post = forecast;

            if (forecast != "block")
            {
                foreach (KeyValuePair<string, string> observation in observed)
                {
                    JsonElement check = frame.GetProperty("checks").GetProperty(observation.Key);
                    string anticipated = check.GetProperty("anticipated").GetString()!;
                    string value = observation.Value;

                    if (value == "ineffective" || (value == "present" && anticipated == "absent"))
                    {
                        post = "block";
                    }
                    else if (post != "block" && value != anticipated)
                    {
                        post = "hold";
                    }
                }

                if (post == "eligible" && observed.Count == 0)
                {
                    post = "not-checked";
                }
            }

            frames.Add(new Dictionary<string, object?>
            {
                ["id"] = frameId,
                ["impact"] = ImpactToObject(current),
                ["delta"] = delta,
                ["predictionGate"] = forecast,
                ["observed"] = observed,
                ["postChangeGate"] = post,
            });

            old = known;
        }

        return new Dictionary<string, object?>
        {
            ["worldId"] = world.GetProperty("id").GetString(),
            ["frames"] = frames,
        };
    }

    private static SecondOrderRiskReceiptDeltaCalculator.ImpactSnapshot BuildImpactSnapshot(
        TopologyState known,
        Dictionary<string, Dictionary<string, List<string>>> faultRows)
    {
        Dictionary<string, HashSet<string>> principalTargets = new(StringComparer.Ordinal);

        foreach ((string principal, string target, string access) in known.Grants)
        {
            if (access == "privileged")
            {
                if (!principalTargets.TryGetValue(principal, out HashSet<string>? targets))
                {
                    targets = new HashSet<string>(StringComparer.Ordinal);
                    principalTargets[principal] = targets;
                }

                targets.Add(target);
            }
        }

        List<string> grants = principalTargets
            .SelectMany(row => row.Value.Select(target => $"{row.Key}/{target}"))
            .Order(StringComparer.Ordinal)
            .ToList();

        List<string> concentration = principalTargets
            .Where(row => row.Value.Count > 1)
            .Select(row => row.Key)
            .Order(StringComparer.Ordinal)
            .ToList();

        Dictionary<string, SecondOrderRiskReceiptDeltaCalculator.FaultRow> faults = faultRows.ToDictionary(
            row => row.Key,
            row => new SecondOrderRiskReceiptDeltaCalculator.FaultRow(row.Value["down"], row.Value["unknown"]),
            StringComparer.Ordinal);

        List<string> sharedFailure = faultRows
            .Where(row => row.Key != "nominal" && row.Value["down"].Count > 1)
            .Select(row => row.Key)
            .Order(StringComparer.Ordinal)
            .ToList();

        return new SecondOrderRiskReceiptDeltaCalculator.ImpactSnapshot(
            known.Complete,
            grants,
            concentration,
            faults,
            sharedFailure);
    }

    private static Dictionary<string, object?> ImpactToObject(SecondOrderRiskReceiptDeltaCalculator.ImpactSnapshot snapshot)
    {
        Dictionary<string, object?> faults = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, SecondOrderRiskReceiptDeltaCalculator.FaultRow> row in snapshot.Faults)
        {
            faults[row.Key] = new Dictionary<string, object?>
            {
                ["down"] = row.Value.Down,
                ["unknown"] = row.Value.Unknown,
            };
        }

        return new Dictionary<string, object?>
        {
            ["complete"] = snapshot.Complete,
            ["privilegedGrants"] = snapshot.PrivilegedGrants,
            ["privilegeConcentration"] = snapshot.PrivilegeConcentration,
            ["faults"] = faults,
            ["sharedFailure"] = snapshot.SharedFailure,
        };
    }

    private static TopologyState ReadTopologyState(JsonElement state) => new(
        state.GetProperty("complete").GetBoolean(),
        state.GetProperty("states").EnumerateObject().ToDictionary(row => row.Name, row => row.Value.GetString()!, StringComparer.Ordinal),
        state.GetProperty("requires").EnumerateObject().ToDictionary(
            row => row.Name,
            row => row.Value.EnumerateArray()
                .Select(group => group.EnumerateArray().Select(member => member.GetString()!).ToList())
                .ToList(),
            StringComparer.Ordinal),
        state.GetProperty("grants").EnumerateArray()
            .Select(row => (row[0].GetString()!, row[1].GetString()!, row[2].GetString()!))
            .ToList());

    private static TopologyState ApplyPatch(TopologyState old, JsonElement patch)
    {
        bool complete = patch.TryGetProperty("complete", out JsonElement completeElement)
            ? completeElement.GetBoolean()
            : old.Complete;

        List<(string, string, string)> grants = patch.TryGetProperty("grants", out JsonElement grantsElement)
            ? grantsElement.EnumerateArray().Select(row => (row[0].GetString()!, row[1].GetString()!, row[2].GetString()!)).ToList()
            : old.Grants.ToList();

        Dictionary<string, string> states = new(old.States, StringComparer.Ordinal);
        Dictionary<string, List<List<string>>> requires = old.Requires.ToDictionary(
            row => row.Key,
            row => row.Value.Select(group => group.ToList()).ToList(),
            StringComparer.Ordinal);

        ApplyDictPatch(patch, "states", states, value => value.GetString()!);
        ApplyRequiresPatch(patch, requires);

        return new TopologyState(complete, states, requires, grants);
    }

    private static void ApplyDictPatch<T>(
        JsonElement patch,
        string property,
        Dictionary<string, T> target,
        Func<JsonElement, T> read)
    {
        if (!patch.TryGetProperty(property, out JsonElement patchElement))
        {
            return;
        }

        foreach (JsonProperty node in patchElement.EnumerateObject())
        {
            if (node.Value.ValueKind == JsonValueKind.Null)
            {
                target.Remove(node.Name);
            }
            else
            {
                target[node.Name] = read(node.Value);
            }
        }
    }

    private static void ApplyRequiresPatch(JsonElement patch, Dictionary<string, List<List<string>>> requires)
    {
        if (!patch.TryGetProperty("requires", out JsonElement requiresPatch))
        {
            return;
        }

        foreach (JsonProperty node in requiresPatch.EnumerateObject())
        {
            if (node.Value.ValueKind == JsonValueKind.Null)
            {
                requires.Remove(node.Name);
            }
            else
            {
                requires[node.Name] = node.Value.EnumerateArray()
                    .Select(group => group.EnumerateArray().Select(member => member.GetString()!).ToList())
                    .ToList();
            }
        }
    }

    private static HashSet<string> CollectDirtyNodes(JsonElement patch, TopologyState old, TopologyState known)
    {
        HashSet<string> dirty = new(StringComparer.Ordinal);

        if (patch.TryGetProperty("states", out JsonElement statesPatch))
        {
            foreach (JsonProperty node in statesPatch.EnumerateObject())
            {
                dirty.Add(node.Name);
            }
        }

        if (patch.TryGetProperty("requires", out JsonElement requiresPatch))
        {
            foreach (JsonProperty node in requiresPatch.EnumerateObject())
            {
                dirty.Add(node.Name);
            }
        }

        HashSet<string> expanded = new(dirty, StringComparer.Ordinal);
        bool changed = true;

        while (changed)
        {
            HashSet<string> follow = [];

            foreach (TopologyState state in new[] { known, old })
            {
                foreach (KeyValuePair<string, List<List<string>>> entry in state.Requires)
                {
                    string consumer = entry.Key;

                    if (entry.Value.Any(group => group.Any(parent => expanded.Contains(parent))))
                    {
                        follow.Add(consumer);
                    }
                }
            }

            changed = !follow.IsSubsetOf(expanded);
            expanded.UnionWith(follow);
        }

        return expanded;
    }

}