using ArchLucid.Decisioning.Analysis;

namespace ArchLucid.Assurance.Fnd129;

internal static class GradualDiagramProjection
{
    internal static int Count(IReadOnlySet<string> present, int day, string[][][] paths)
    {
        // Route-local fact nodes avoid creating a synthetic path by stitching witnesses
        // together. The two routes for the first asset converge on its one target.
        List<string> source = ["flowchart LR"];
        int nodes = 0;
        for (int asset = 0; asset < paths.Length; asset++)
        {
            string entry = $"entry{asset}";
            string target = $"asset{asset}";
            source.Add($"{entry}[\"Ingress control\"]");
            source.Add($"{target}[\"SQL Database {asset}\"]");
            nodes += 2;
            for (int path = 0; path < paths[asset].Length; path++)
            {
                string? prior = entry;
                for (int hop = 0; hop < paths[asset][path].Length; hop++)
                {
                    if (!present.Contains(paths[asset][path][hop]))
                    {
                        prior = null;
                        break;
                    }

                    string witness = $"w{asset}p{path}h{hop}";
                    source.Add($"{witness}[\"Modeled route\"]");
                    source.Add($"{prior} --> {witness}");
                    nodes++;
                    prior = witness;
                }

                if (prior is not null)
                    source.Add($"{prior} --> {target}");
            }
        }

        var snapshot = CountDiagramIntake.Compile(source, nodes, day, "gradual");
        HashSet<string> reached = new(StringComparer.Ordinal);
        for (int asset = 0; asset < paths.Length; asset++)
        {
            if (!SegmentationSemanticsPathAnalyzer.HasPathToSensitiveTarget(snapshot, $"diagram-node:entry{asset}",
                    out var target, out _))
                continue;

            string identity = $"diagram-node:asset{asset}";
            if (target?.NodeId != identity)
                throw new InvalidDataException("The route reached an unrelated modeled asset.");

            reached.Add(identity);
        }

        return reached.Count;
    }
}
