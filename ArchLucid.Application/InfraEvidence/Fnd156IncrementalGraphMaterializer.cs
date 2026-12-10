using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence;

internal static class Fnd156IncrementalGraphMaterializer
{
    public static Dictionary<string, Fnd156SymbolicTransition> ResolveGraph(
        JsonElement frame,
        string mode,
        ref Dictionary<string, Fnd156SymbolicTransition> previousGraph)
    {
        if (string.Equals(mode, "full", StringComparison.Ordinal))
        {
            previousGraph = Fnd156SymbolicTransitionParser.ParseGraph(frame.GetProperty("transitions"));

            return previousGraph;
        }

        if (!string.Equals(mode, "incremental", StringComparison.Ordinal))
        {
            throw new ArgumentException("Mode must be full or incremental.", nameof(mode));
        }

        if (frame.TryGetProperty("patch", out JsonElement patch))
        {
            Dictionary<string, Fnd156SymbolicTransition> working = new(previousGraph, StringComparer.Ordinal);
            ApplyPatch(patch, working);
            previousGraph = working;

            return previousGraph;
        }

        Dictionary<string, Fnd156SymbolicTransition> current =
            Fnd156SymbolicTransitionParser.ParseGraph(frame.GetProperty("transitions"));

        if (previousGraph.Count == 0)
        {
            previousGraph = current;

            return previousGraph;
        }

        Dictionary<string, Fnd156SymbolicTransition> merged = new(previousGraph, StringComparer.Ordinal);

        foreach (string removedId in previousGraph.Keys.Except(current.Keys).ToList())
        {
            merged.Remove(removedId);
        }

        foreach ((string id, Fnd156SymbolicTransition edge) in current)
        {
            if (!merged.TryGetValue(id, out Fnd156SymbolicTransition? existing)
                || !TransitionsEqual(existing, edge))
            {
                merged[id] = edge;
            }
        }

        previousGraph = merged;

        return previousGraph;
    }

    private static void ApplyPatch(JsonElement patch, Dictionary<string, Fnd156SymbolicTransition> graph)
    {
        foreach (JsonElement removed in patch.GetProperty("removed").EnumerateArray())
        {
            string id = removed.GetString() ?? string.Empty;
            graph.Remove(id);
        }

        foreach (JsonElement upsert in patch.GetProperty("upsert").EnumerateArray())
        {
            Fnd156SymbolicTransition edge = Fnd156SymbolicTransitionParser.ParseEdge(upsert);
            graph[edge.Id] = edge;
        }
    }

    private static bool TransitionsEqual(Fnd156SymbolicTransition left, Fnd156SymbolicTransition right) =>
        left.Id == right.Id
        && left.From == right.From
        && left.To == right.To
        && left.Principal == right.Principal
        && left.NextPrincipal == right.NextPrincipal
        && left.Scope == right.Scope
        && left.Evidence == right.Evidence
        && left.Condition == right.Condition
        && left.Begin == right.Begin
        && left.End == right.End
        && left.NeedsPermit == right.NeedsPermit
        && left.GrantUntil == right.GrantUntil
        && left.IndividualConfidence == right.IndividualConfidence;
}