using System.Text.Json;

using ArchLucid.Application.Governance;

namespace ArchLucid.Application.Assurance.Fnd140;

internal static class Fnd140SyntheticBindings
{
    private const string SyntheticPolicyRevision = "fnd140-p1";

    internal static IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> FromWorld(JsonElement world)
    {
        List<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings = new();
        foreach (JsonElement approvalRow in world.GetProperty("approvals").EnumerateArray())
        {
            string approvalId = approvalRow.GetProperty("id").GetString()!;
            string finding = approvalRow.GetProperty("finding").GetString()!;
            int expiresAt = approvalRow.GetProperty("expiresAt").GetInt32();
            string[] surfaces = approvalRow.TryGetProperty("conditions", out JsonElement conditions)
                                 && conditions.ValueKind != JsonValueKind.Null
                ? ReadTokens(conditions.GetProperty("surface"))
                : Array.Empty<string>();

            bindings.Add(new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                approvalId,
                finding,
                $"{finding}-control",
                $"{finding}-resource",
                surfaces,
                expiresAt,
                SyntheticPolicyRevision));
        }

        return bindings;
    }

    internal static ConditionalRiskAcceptanceRevalidationSelector.ChangeSet FromFactChanges(
        int atTick,
        IReadOnlyDictionary<string, JsonElement> previousFacts,
        IReadOnlyDictionary<string, JsonElement> factChanges)
    {
        List<string> touchedFindings = factChanges.Keys.OrderBy(static key => key, StringComparer.Ordinal).ToList();
        List<string> touchedSurfaces = new();
        foreach ((string finding, JsonElement nextFact) in factChanges)
        {
            if (!nextFact.TryGetProperty("surface", out JsonElement surfaceElement))
                continue;

            string[] observed = ReadTokens(surfaceElement);
            if (previousFacts.TryGetValue(finding, out JsonElement previousFact)
                && previousFact.TryGetProperty("surface", out JsonElement previousSurfaceElement))
            {
                HashSet<string> previous = new(ReadTokens(previousSurfaceElement), StringComparer.Ordinal);

                foreach (string token in observed)
                {
                    if (!previous.Contains(token))
                        touchedSurfaces.Add(token);
                }
            }
            else
            {
                touchedSurfaces.AddRange(observed);
            }
        }

        touchedSurfaces.Sort(StringComparer.Ordinal);
        return new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
            touchedFindings,
            Array.Empty<string>(),
            Array.Empty<string>(),
            touchedSurfaces,
            SyntheticPolicyRevision,
            atTick,
            IncompleteLineage: false);
    }

    private static string[] ReadTokens(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToArray();
}