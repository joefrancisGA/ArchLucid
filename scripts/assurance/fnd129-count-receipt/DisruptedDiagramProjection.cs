using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Decisioning.Analysis;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Diagram;

namespace ArchLucid.Assurance.Fnd129;

internal static class DisruptedDiagramProjection
{
    private static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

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

        var parser = new StructuredDiagramParseRouter([new MermaidDiagramSourceParser()]);
        var parsed = parser.Parse(new()
        {
            Name = $"disrupted-{day}.mmd", Format = DiagramSourceFormats.Mermaid, Content = string.Join('\n', source),
        });
        Require(parsed.Warnings.Count == 0, "Diagram parse reported warnings.");
        Require(parsed.LabelOnlyInferenceConfidence.HasValue, "Diagram parse did not report inference confidence.");
        string evidenceId = $"fnd129-disrupted-{day}";
        parsed.Model.SourceEvidenceItemId = evidenceId;
        parsed.Model.ExtractionMethod = DiagramExtractionMethods.StructuredParse;
        var compiled = new ArchitectureDiagramToGraphCompiler().Compile(parsed.Model, new()
        {
            RunId = Key(3000 + day), ContextSnapshotId = Key(4000 + day), GraphSnapshotId = Key(5000 + day),
            CreatedUtc = Epoch.AddDays(day),
            LabelOnlyInferenceConfidence = parsed.LabelOnlyInferenceConfidence.GetValueOrDefault(),
        });
        Require(compiled.Warnings.Count == 0, "Diagram compilation reported warnings.");
        Require(compiled.Snapshot.Nodes.Count == present.Count, "Diagram compilation changed the node count.");
        foreach (var edge in compiled.Snapshot.Edges)
        {
            Require(edge.InferenceSource == GraphEdgeInferenceSources.StructuredParse
                && edge.Properties.GetValueOrDefault(StructuredDiagramGraphPropertyKeys.SourceEvidenceItemId) == evidenceId
                && edge.Properties.GetValueOrDefault(StructuredDiagramGraphPropertyKeys.ProvenanceKind)
                    == StructuredDiagramGraphProvenanceKinds.DeterministicInference, "Diagram edge provenance changed.");
        }

        if (!SegmentationSemanticsPathAnalyzer.HasPathToSensitiveTarget(compiled.Snapshot, "diagram-node:edge",
                out var target, out _))
            return 0;

        Require(target?.NodeId == "diagram-node:service", "The modeled target is outside this fixture.");
        return 1;
    }

    private static Guid Key(int value) => new(value, 0, 0, new byte[8]);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }
}
