import { countDiagramOutlineComponents } from "@/lib/infra-evidence/diagram-outline-connected-components";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";

export type BuildDiagramWalkthroughOptions = {
  readonly subgraphCount?: number | null;
};

export function buildDiagramWalkthrough(
  outline: InfraEvidenceMermaidOutline,
  options?: BuildDiagramWalkthroughOptions,
): string {
  const nodeCount = outline.nodes.length;
  const edgeCount = outline.edges.length;

  if (nodeCount === 0) {
    return "Stored inventory resources were not listed on this diagram snapshot.";
  }

  const componentCount = countDiagramOutlineComponents(outline, { includeTrivial: true });

  const componentLabel = componentCount === 1 ? "component" : "components";
  const sourceCounts = [
    { source: "observed", count: outline.edges.filter((edge) => edge.source === "observed").length },
    { source: "declared", count: outline.edges.filter((edge) => edge.source === "declared").length },
    { source: "probable", count: outline.edges.filter((edge) => edge.source === "probable").length },
    { source: "inferred", count: outline.edges.filter((edge) => edge.source === "inferred").length },
    { source: "source not stored", count: outline.edges.filter((edge) => edge.source === "missing").length },
  ].filter((entry) => entry.count > 0);
  const relationshipSourceSummary = sourceCounts
    .map((entry) => `${entry.count} ${entry.source}`)
    .join(", ");
  const notObservedSentence = outline.edges.some(
    (edge) => edge.source === "declared" || edge.source === "probable" || edge.source === "inferred",
  )
    ? " Declared, probable, and inferred relationships are on this inventory diagram. They are not observed Azure connections."
    : "";
  const relationshipSummary = edgeCount === 0
    ? " No relationships were parsed from this diagram snapshot. That is not a stored finding that these resources have no links."
    : relationshipSourceSummary.length > 0
      ? ` ${edgeCount} relationships (${relationshipSourceSummary}).`
      : ` ${edgeCount} relationships.`;

  const subgraphCount = options?.subgraphCount;

  const subgraphSummary =
    typeof subgraphCount === "number" && Number.isFinite(subgraphCount)
      ? ` ${subgraphCount} ${subgraphCount === 1 ? "subgraph" : "subgraphs"}.`
      : "";

  return `${nodeCount} resources in stored inventory across ${componentCount} connected ${componentLabel}.${relationshipSummary}${subgraphSummary}${notObservedSentence}`;
}
