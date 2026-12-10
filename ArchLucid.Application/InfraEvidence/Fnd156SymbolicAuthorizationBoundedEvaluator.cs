using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-156 bounded queue traversal aligned with the independent symbolic oracle.</summary>
internal static class Fnd156SymbolicAuthorizationBoundedEvaluator
{
    private const int MaxTick = 6;

    public static Fnd156StatefulAuthorizationFrameReceipt EvaluateFrame(
        JsonElement world,
        JsonElement frame,
        IReadOnlyDictionary<string, Fnd156SymbolicTransition> graph)
    {
        string frameId = frame.GetProperty("id").GetString() ?? string.Empty;
        int budget = frame.GetProperty("budget").GetInt32();
        bool coverage = frame.GetProperty("coverage").GetBoolean();

        if (!coverage)
        {
            return Withhold(frameId, AttackerSecurityStatePathFeasibilityStatusKind.Unknown, "coverage", expanded: 0, reused: false);
        }

        string worldScope = world.GetProperty("scope").GetString() ?? string.Empty;
        string goal = world.GetProperty("goal").GetString() ?? string.Empty;
        int horizon = world.GetProperty("horizon").GetInt32();
        Fnd156SymbolicState initial = ReadInitial(world);

        Dictionary<(string Node, string Principal), List<Fnd156SymbolicTransition>> indexed = IndexGraph(graph);
        Queue<(List<Fnd156StatefulAuthorizationWitnessState> Path, bool Supported)> queue = new();
        HashSet<(string Node, string Principal, int Tick, int PermitUntil, bool Supported)> visited = [];
        queue.Enqueue((CreateOriginWitness(initial), true));

        bool possible = false;
        int expanded = 0;

        while (queue.Count > 0)
        {
            (List<Fnd156StatefulAuthorizationWitnessState> path, bool supported) = queue.Dequeue();
            Fnd156StatefulAuthorizationWitnessState point = path[^1];
            Fnd156SymbolicState state = new(point.Node, point.Principal, point.Tick, point.PermitUntil);

            if (string.Equals(state.Node, goal, StringComparison.Ordinal))
            {
                if (supported)
                {
                    return Feasible(frameId, path, expanded);
                }

                possible = true;
                continue;
            }

            if (path.Count > horizon)
            {
                continue;
            }

            if (expanded == budget)
            {
                return Withhold(frameId, AttackerSecurityStatePathFeasibilityStatusKind.Unknown, "budget", expanded, reused: false);
            }

            (string Node, string Principal, int Tick, int PermitUntil, bool Supported) visitKey =
                (state.Node, state.Principal, state.Tick, state.PermitUntil, supported);

            if (visited.Contains(visitKey))
            {
                continue;
            }

            visited.Add(visitKey);
            expanded++;

            if (!indexed.TryGetValue((state.Node, state.Principal), out List<Fnd156SymbolicTransition>? edges))
            {
                continue;
            }

            foreach (Fnd156SymbolicTransition edge in edges)
            {
                TransitionOutcome? outcome = TryTransition(state, edge, worldScope);

                if (outcome is null)
                {
                    continue;
                }

                bool pathStillSupported = supported && outcome.Value.Certain;
                Fnd156StatefulAuthorizationWitnessState following = new()
                {
                    Via = edge.Id,
                    Node = outcome.Value.State.Node,
                    Principal = outcome.Value.State.Principal,
                    Tick = outcome.Value.State.Tick,
                    PermitUntil = outcome.Value.State.PermitUntil,
                };

                List<Fnd156StatefulAuthorizationWitnessState> nextPath = [..path, following];
                queue.Enqueue((nextPath, pathStillSupported));
            }
        }

        if (possible)
        {
            return Withhold(frameId, AttackerSecurityStatePathFeasibilityStatusKind.Unknown, "conditional", expanded, reused: false);
        }

        return Withhold(frameId, AttackerSecurityStatePathFeasibilityStatusKind.Infeasible, "no-compatible-state", expanded, reused: false);
    }

    private static Fnd156SymbolicState ReadInitial(JsonElement world)
    {
        JsonElement initial = world.GetProperty("initial");

        return new Fnd156SymbolicState(
            initial.GetProperty("node").GetString() ?? string.Empty,
            initial.GetProperty("principal").GetString() ?? string.Empty,
            initial.GetProperty("tick").GetInt32(),
            initial.GetProperty("permitUntil").GetInt32());
    }

    private static List<Fnd156StatefulAuthorizationWitnessState> CreateOriginWitness(Fnd156SymbolicState initial) =>
    [
        new()
        {
            Via = null,
            Node = initial.Node,
            Principal = initial.Principal,
            Tick = initial.Tick,
            PermitUntil = initial.PermitUntil,
        },
    ];

    private static Dictionary<(string Node, string Principal), List<Fnd156SymbolicTransition>> IndexGraph(
        IReadOnlyDictionary<string, Fnd156SymbolicTransition> graph)
    {
        Dictionary<(string Node, string Principal), List<Fnd156SymbolicTransition>> indexed = [];

        foreach (Fnd156SymbolicTransition edge in graph.Values.OrderBy(edge => edge.Id, StringComparer.Ordinal))
        {
            (string, string) key = (edge.From, edge.Principal);

            if (!indexed.TryGetValue(key, out List<Fnd156SymbolicTransition>? list))
            {
                list = [];
                indexed[key] = list;
            }

            list.Add(edge);
        }

        return indexed;
    }

    private static TransitionOutcome? TryTransition(
        Fnd156SymbolicState state,
        Fnd156SymbolicTransition edge,
        string worldScope)
    {
        if (!string.Equals(state.Node, edge.From, StringComparison.Ordinal)
            || !string.Equals(state.Principal, edge.Principal, StringComparison.Ordinal)
            || !string.Equals(worldScope, edge.Scope, StringComparison.Ordinal)
            || state.Tick < edge.Begin
            || state.Tick >= edge.End
            || state.Tick >= MaxTick
            || (edge.NeedsPermit && state.Tick >= state.PermitUntil)
            || string.Equals(edge.Condition, "not-met", StringComparison.Ordinal)
            || string.Equals(edge.Evidence, "denied", StringComparison.Ordinal))
        {
            return null;
        }

        bool certain = string.Equals(edge.Evidence, "known", StringComparison.Ordinal)
            && string.Equals(edge.Condition, "met", StringComparison.Ordinal);

        int carry = string.Equals(edge.NextPrincipal, state.Principal, StringComparison.Ordinal)
            ? state.PermitUntil
            : 0;

        int permitUntil = Math.Max(carry, edge.GrantUntil);
        Fnd156SymbolicState next = new(edge.To, edge.NextPrincipal, state.Tick + 1, permitUntil);

        return new TransitionOutcome(next, certain);
    }

    private static Fnd156StatefulAuthorizationFrameReceipt Feasible(
        string frameId,
        List<Fnd156StatefulAuthorizationWitnessState> witness,
        int expanded) =>
        new()
        {
            Id = frameId,
            Status = AttackerSecurityStatePathFeasibilityStatusKind.Feasible,
            Reason = "verified-model",
            Gate = AttackerSecurityStatePathFeasibilityGateKind.ModelSupported,
            Witness = witness,
            ExpandedStates = expanded,
            Reused = false,
        };

    private static Fnd156StatefulAuthorizationFrameReceipt Withhold(
        string frameId,
        string status,
        string reason,
        int expanded,
        bool reused) =>
        new()
        {
            Id = frameId,
            Status = status,
            Reason = reason,
            Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold,
            ExpandedStates = expanded,
            Reused = reused,
        };

    private readonly struct TransitionOutcome(Fnd156SymbolicState state, bool certain)
    {
        public Fnd156SymbolicState State { get; } = state;

        public bool Certain { get; } = certain;
    }
}