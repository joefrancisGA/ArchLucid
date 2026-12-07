import {
  architectureDiagramProvenanceActiveEdgeCount,
  architectureDiagramProvenanceActiveNodeCount,
  summarizeArchitectureDiagramProvenance,
} from "@/lib/architecture/architecture-diagram-provenance";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

export function buildArchitectureDiagramWalkthrough(model: ArchitectureDiagramModel | null): string | null {
  if (model === null) {
    return null;
  }

  const summary = summarizeArchitectureDiagramProvenance(model);
  const nodeCount = architectureDiagramProvenanceActiveNodeCount(summary);
  const edgeCount = architectureDiagramProvenanceActiveEdgeCount(summary);

  if (nodeCount === 0 && edgeCount === 0) {
    return "Diagram model was stored empty — no components or lines to summarize.";
  }

  const pendingCount = summary.unconfirmedInferredCount;
  const pendingSentence =
    pendingCount > 0
      ? ` ${pendingCount} inferred ${pendingCount === 1 ? "element" : "elements"} still need architect confirmation.`
      : "";

  if (nodeCount === 0) {
    return `${edgeCount} connections on this review diagram with no components listed.${pendingSentence}`;
  }

  return `${nodeCount} components and ${edgeCount} connections on this review diagram.${pendingSentence}`;
}