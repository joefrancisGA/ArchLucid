using ArchLucid.Decisioning.Analysis;

namespace ArchLucid.Assurance.Fnd129;

internal static class DisruptedDiagramProjection
{
    internal static int Count(IReadOnlySet<string> present, int day)
    {
        // Serialize only modeled facts delivered or reconciled by this checkpoint.
        // Graph nodes and connectors must come from production diagram intake.
        List<string> source = ["flowchart LR"];
        foreach (string fact in present.Order(StringComparer.Ordinal))
        {
            string label = fact switch
            {
                "edge" => "Ingress control",
                "route" => "Modeled route",
                "service" => "SQL Database",
                "unrelated" => "Unrelated worker",
                _ => throw new InvalidOperationException("Unknown disrupted-delivery fact."),
            };
            source.Add($"{fact}[\"{label}\"]");
        }

        if (present.Contains("edge") && present.Contains("route"))
            source.Add("edge --> route");
        if (present.Contains("route") && present.Contains("service"))
            source.Add("route --> service");

        var snapshot = CountDiagramIntake.Compile(source, present.Count, day, "disrupted");

        if (!SegmentationSemanticsPathAnalyzer.HasPathToSensitiveTarget(snapshot, "diagram-node:edge",
                out var target, out _))
            return 0;

        Require(target?.NodeId == "diagram-node:service", "The modeled target is outside this fixture.");
        return 1;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }
}
