using System.Collections.Frozen;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>
/// Computes advisory impact from a single caller-supplied snapshot. This API does not
/// discover dependencies, verify evidence or authorization, or execute changes.
/// </summary>
public static class OperationalImpactEvaluator
{
    private const int MaxNodes = 128;
    private const int MaxGroups = 16;
    private const int MaxAlternatives = 16;
    private const int MaxEdges = 4096;

    public static OperationalImpactAssessment Assess(OperationalScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(scenario.Nodes);
        if (scenario.Nodes.Count is < 1 or > MaxNodes)
            throw new ArgumentException("Operational graph size is outside the evaluation budget.", nameof(scenario));

        var nodes = scenario.Nodes.ToArray();
        var indices = new Dictionary<string, int>(nodes.Length, StringComparer.Ordinal);
        for (int i = 0; i < nodes.Length; i++)
        {
            OperationalDependencyNode node = nodes[i];
            if (node is null || !ValidId(node.Id) || !Enum.IsDefined(node.State) ||
                !indices.TryAdd(node.Id, i))
                throw new ArgumentException("Invalid or duplicate operational node.", nameof(scenario));
        }

        HashSet<int> removed = ResolveTargets(scenario.Removed, indices, nameof(scenario));
        int edges = 0;
        var normalized = new Node[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            OperationalDependencyNode node = nodes[i];
            IReadOnlyList<IReadOnlyList<string>> groups = node.Requires;
            if (groups is null || groups.Count > MaxGroups)
                throw new ArgumentException("Invalid operational dependency groups.", nameof(scenario));

            var dependencies = new int[groups.Count][];
            for (int j = 0; j < groups.Count; j++)
            {
                IReadOnlyList<string> alternatives = groups[j];
                if (alternatives is null || alternatives.Count is < 1 or > MaxAlternatives ||
                    (edges += alternatives.Count) > MaxEdges)
                    throw new ArgumentException("Invalid or oversized dependency alternatives.", nameof(scenario));

                dependencies[j] = ResolveTargets(alternatives, indices, nameof(scenario)).ToArray();
            }

            normalized[i] = new Node(node.State, node.Critical, removed.Contains(i), dependencies);
        }

        // Availability is monotone: adding a surviving dependency cannot hurt any
        // service. Extreme assignments therefore bound all consistent outcomes.
        // Starting from bottom/top also conservatively bounds unanchored cycles.
        bool[] best = Propagate(normalized, optimistic: true);
        bool[] worst = scenario.TopologyComplete ? Propagate(normalized, optimistic: false) : new bool[nodes.Length];
        var states = new Dictionary<string, OperationalAvailability>(nodes.Length, StringComparer.Ordinal);
        int minimum = 0;
        int maximum = 0;
        for (int i = 0; i < nodes.Length; i++)
        {
            states.Add(nodes[i].Id, worst[i] ? OperationalAvailability.Available :
                best[i] ? OperationalAvailability.Unknown : OperationalAvailability.Unavailable);
            if (normalized[i].Critical)
            {
                minimum += best[i] ? 0 : 1;
                maximum += worst[i] ? 0 : 1;
            }
        }

        return new OperationalImpactAssessment(states.ToFrozenDictionary(StringComparer.Ordinal),
            minimum, maximum, scenario.TopologyComplete);
    }

    public static OperationalSafetyReview Review(OperationalImpactAssessment impact, OperationalSafetyPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(impact);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(policy.Protected);
        if (policy.MaxCriticalOutages < 0 || policy.MaxCriticalOutages > impact.Services.Count ||
            policy.Protected.Count > impact.Services.Count)
            throw new ArgumentException("Invalid operational safety policy bounds.", nameof(policy));

        var violated = new List<string>();
        var uncertain = new List<string>();
        AddPrerequisite(policy.Preflight, "preflight", violated, uncertain);
        AddPrerequisite(policy.Rollback, "rollback", violated, uncertain);
        AddPrerequisite(policy.Approval, "approval", violated, uncertain);

        var targets = new HashSet<string>(StringComparer.Ordinal);
        foreach (string target in policy.Protected)
        {
            if (!ValidId(target) || !targets.Add(target) || !impact.Services.TryGetValue(target, out var state))
                throw new ArgumentException("Invalid or duplicate protected service.", nameof(policy));

            if (state == OperationalAvailability.Unavailable)
                violated.Add("protected-service-unavailable");
            else if (state == OperationalAvailability.Unknown)
                uncertain.Add("protected-service-uncertain");
        }

        if (impact.MinimumCriticalOutages > policy.MaxCriticalOutages)
            violated.Add("critical-outage-budget-exceeded");
        else if (impact.MaximumCriticalOutages > policy.MaxCriticalOutages)
            uncertain.Add("critical-outage-budget-uncertain");

        if (!impact.TopologyComplete)
            uncertain.Add("topology-incomplete");

        OperationalSafety decision = violated.Count > 0 ? OperationalSafety.Unsafe :
            uncertain.Count > 0 ? OperationalSafety.Unknown : OperationalSafety.Safe;
        return new OperationalSafetyReview(decision,
            Array.AsReadOnly(violated.Concat(uncertain).Distinct(StringComparer.Ordinal).ToArray()));
    }

    private static void AddPrerequisite(bool? supplied, string name, List<string> violated, List<string> uncertain)
    {
        if (supplied is false)
            violated.Add(name + "-failed");
        else if (supplied is null)
            uncertain.Add(name + "-unverified");
    }

    private static HashSet<int> ResolveTargets(
        IReadOnlyList<string> targets, Dictionary<string, int> indices, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(targets);
        if (targets.Count > indices.Count)
            throw new ArgumentException("Too many operational graph references.", parameterName);

        var result = new HashSet<int>();
        foreach (string target in targets)
        {
            if (!ValidId(target) || !indices.TryGetValue(target, out int index) || !result.Add(index))
                throw new ArgumentException("Unknown or duplicate operational graph reference.", parameterName);
        }

        return result;
    }

    private static bool ValidId(string? id) =>
        id is { Length: > 0 and <= 512 } && !char.IsWhiteSpace(id[0]) &&
        !char.IsWhiteSpace(id[^1]) && !id.Any(char.IsControl);

    private static bool[] Propagate(Node[] nodes, bool optimistic)
    {
        var state = new bool[nodes.Length];
        if (optimistic)
            Array.Fill(state, true);

        bool changed;
        do
        {
            changed = false;
            for (int i = 0; i < nodes.Length; i++)
            {
                Node node = nodes[i];
                bool available = !node.Removed &&
                    (node.State == OperationalAvailability.Available ||
                     (optimistic && node.State == OperationalAvailability.Unknown)) &&
                    AllGroupsAvailable(node.Dependencies, state);
                changed |= available != state[i];
                state[i] = available;
            }
        }
        while (changed);

        return state;
    }

    private static bool AllGroupsAvailable(int[][] groups, bool[] state)
    {
        foreach (int[] alternatives in groups)
        {
            if (!Array.Exists(alternatives, index => state[index]))
                return false;
        }

        return true;
    }

    private sealed record Node(OperationalAvailability State, bool Critical, bool Removed, int[][] Dependencies);
}
