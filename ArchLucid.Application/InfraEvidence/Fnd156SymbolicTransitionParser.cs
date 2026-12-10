using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence;

internal static class Fnd156SymbolicTransitionParser
{
    public static Dictionary<string, Fnd156SymbolicTransition> ParseGraph(JsonElement transitions)
    {
        Dictionary<string, Fnd156SymbolicTransition> graph = new(StringComparer.Ordinal);

        foreach (JsonElement edge in transitions.EnumerateArray())
        {
            Fnd156SymbolicTransition transition = ParseEdge(edge);
            graph[transition.Id] = transition;
        }

        return graph;
    }

    public static Fnd156SymbolicTransition ParseEdge(JsonElement edge) =>
        new()
        {
            Id = edge.GetProperty("id").GetString() ?? string.Empty,
            From = edge.GetProperty("from").GetString() ?? string.Empty,
            To = edge.GetProperty("to").GetString() ?? string.Empty,
            Principal = edge.GetProperty("principal").GetString() ?? string.Empty,
            NextPrincipal = edge.GetProperty("nextPrincipal").GetString() ?? string.Empty,
            Scope = edge.GetProperty("scope").GetString() ?? string.Empty,
            Evidence = edge.GetProperty("evidence").GetString() ?? string.Empty,
            Condition = edge.GetProperty("condition").GetString() ?? string.Empty,
            Begin = edge.GetProperty("begin").GetInt32(),
            End = edge.GetProperty("end").GetInt32(),
            NeedsPermit = edge.GetProperty("needsPermit").GetBoolean(),
            GrantUntil = edge.GetProperty("grantUntil").GetInt32(),
            IndividualConfidence = edge.GetProperty("individualConfidence").GetString() ?? string.Empty,
        };
}