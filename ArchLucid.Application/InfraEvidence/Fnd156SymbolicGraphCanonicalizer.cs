using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence;

internal static class Fnd156SymbolicGraphCanonicalizer
{
    private static readonly JsonSerializerOptions CanonicalOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Digest(
        IReadOnlyDictionary<string, Fnd156SymbolicTransition> graph,
        JsonElement frame)
    {
        List<object> transitions = graph.Values
            .OrderBy(edge => edge.Id, StringComparer.Ordinal)
            .Select(ToCanonicalObject)
            .ToList();

        object payload = new
        {
            coverage = frame.GetProperty("coverage").GetBoolean(),
            budget = frame.GetProperty("budget").GetInt32(),
            revision = frame.GetProperty("revision").GetString() ?? string.Empty,
            transitions,
        };

        string canonical = JsonSerializer.Serialize(payload, CanonicalOptions);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string DigestGraph(IReadOnlyDictionary<string, Fnd156SymbolicTransition> graph)
    {
        List<object> transitions = graph.Values
            .OrderBy(edge => edge.Id, StringComparer.Ordinal)
            .Select(ToCanonicalObject)
            .ToList();

        string canonical = JsonSerializer.Serialize(transitions, CanonicalOptions);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static object ToCanonicalObject(Fnd156SymbolicTransition edge) =>
        new
        {
            id = edge.Id,
            from = edge.From,
            to = edge.To,
            principal = edge.Principal,
            nextPrincipal = edge.NextPrincipal,
            scope = edge.Scope,
            evidence = edge.Evidence,
            condition = edge.Condition,
            begin = edge.Begin,
            end = edge.End,
            needsPermit = edge.NeedsPermit,
            grantUntil = edge.GrantUntil,
            individualConfidence = edge.IndividualConfidence,
        };
}