namespace ArchLucid.Application.Assurance.Fnd150;

internal static class SecondOrderRiskReceiptDeltaCalculator
{
    internal sealed record ImpactSnapshot(
        bool Complete,
        IReadOnlyList<string> PrivilegedGrants,
        IReadOnlyList<string> PrivilegeConcentration,
        IReadOnlyDictionary<string, FaultRow> Faults,
        IReadOnlyList<string> SharedFailure);

    internal sealed record FaultRow(IReadOnlyList<string> Down, IReadOnlyList<string> Unknown);

    internal static Dictionary<string, List<string>> ComputeDelta(ImpactSnapshot before, ImpactSnapshot after)
    {
        HashSet<string> initial = Entries(before);
        HashSet<string> finalEntries = Entries(after);

        Dictionary<string, List<string>> result = new(StringComparer.Ordinal)
        {
            ["introduced"] = [],
            ["removed"] = [],
            ["retained"] = [],
            ["unresolved"] = [],
        };

        foreach (string key in initial.Union(finalEntries).Order(StringComparer.Ordinal))
        {
            ImpactSnapshot opposite;
            string label;

            if (finalEntries.Contains(key) && initial.Contains(key))
            {
                label = "retained";
                opposite = after;
            }
            else if (initial.Contains(key))
            {
                label = UnavailableProof(key, after) ? "unresolved" : "removed";
                opposite = after;
            }
            else
            {
                label = UnavailableProof(key, before) ? "unresolved" : "introduced";
                opposite = before;
            }

            _ = opposite;
            result[label].Add(key);
        }

        return result;
    }

    private static HashSet<string> Entries(ImpactSnapshot value)
    {
        HashSet<string> result = new(StringComparer.Ordinal);

        foreach (string grant in value.PrivilegedGrants)
        {
            result.Add($"grant/{grant}");
        }

        foreach (string principal in value.PrivilegeConcentration)
        {
            result.Add($"privilege/{principal}");
        }

        foreach (string fault in value.SharedFailure)
        {
            result.Add($"shared/{fault}");
        }

        foreach (KeyValuePair<string, FaultRow> fault in value.Faults)
        {
            foreach (string service in fault.Value.Down)
            {
                result.Add($"fault/{fault.Key}/{service}");
            }
        }

        return result;
    }

    private static bool UnavailableProof(string key, ImpactSnapshot opposite)
    {
        string[] parts = key.Split('/', 3);

        if (parts[0] is "grant" or "privilege")
        {
            return !opposite.Complete;
        }

        FaultRow target = opposite.Faults[parts[1]];

        if (parts[0] == "shared")
        {
            return target.Down.Count + target.Unknown.Count > 1;
        }

        return target.Unknown.Contains(parts[2]);
    }
}