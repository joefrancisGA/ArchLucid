using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Diagram;

namespace ArchLucid.Assurance.Fnd129;

internal static class CountDiagramIntake
{
    private static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    internal static GraphSnapshot Compile(IReadOnlyList<string> source, int nodeCount, int day, string diagram)
    {
        var parser = new StructuredDiagramParseRouter([new MermaidDiagramSourceParser()]);
        var parsed = parser.Parse(new()
        {
            Name = $"{diagram}-{day}.mmd", Format = DiagramSourceFormats.Mermaid, Content = string.Join('\n', source),
        });
        Require(parsed.Warnings.Count == 0, "Diagram parse reported warnings.");
        Require(parsed.LabelOnlyInferenceConfidence.HasValue, "Diagram parse did not report inference confidence.");
        string evidenceId = $"fnd129-{diagram}-{day}";
        parsed.Model.SourceEvidenceItemId = evidenceId;
        parsed.Model.ExtractionMethod = DiagramExtractionMethods.StructuredParse;
        var compiled = new ArchitectureDiagramToGraphCompiler().Compile(parsed.Model, new()
        {
            RunId = Key(3000 + day), ContextSnapshotId = Key(4000 + day), GraphSnapshotId = Key(5000 + day),
            CreatedUtc = Epoch.AddDays(day),
            LabelOnlyInferenceConfidence = parsed.LabelOnlyInferenceConfidence.GetValueOrDefault(),
        });
        Require(compiled.Warnings.Count == 0, "Diagram compilation reported warnings.");
        Require(compiled.Snapshot.Nodes.Count == nodeCount, "Diagram compilation changed the node count.");
        foreach (var edge in compiled.Snapshot.Edges)
        {
            Require(edge.InferenceSource == GraphEdgeInferenceSources.StructuredParse
                && edge.Properties.GetValueOrDefault(StructuredDiagramGraphPropertyKeys.SourceEvidenceItemId) == evidenceId
                && edge.Properties.GetValueOrDefault(StructuredDiagramGraphPropertyKeys.ProvenanceKind)
                    == StructuredDiagramGraphProvenanceKinds.DeterministicInference, "Diagram edge provenance changed.");
        }

        return compiled.Snapshot;
    }

    private static Guid Key(int value) => new(value, 0, 0, new byte[8]);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }
}
