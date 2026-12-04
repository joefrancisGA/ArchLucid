import type { DiagramConnectorVisibilitySelection } from "@/lib/architecture/architecture-diagram-connector-visibility";
import {
  findDiagramVisibleShortestPath,
  formatDiagramVisiblePathEdgeKey,
  type DiagramVisiblePathResult,
} from "@/lib/infra-evidence/diagram-visible-path-finder";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";
import {
  resolveDiagramOutlinePathEndpoint,
  type DiagramOutlinePathEndpointResolution,
} from "@/lib/infra-evidence/resolve-diagram-outline-path-endpoint";

export const DIAGRAM_VISIBLE_PATH_EMPTY_STATUS =
  "No visible path on this view. Try Network mode or a neighborhood seed." as const;

export const DIAGRAM_PATH_ENDPOINT_AMBIGUOUS_STATUS =
  "More than one outline node matched — pick a node from the outline table." as const;

export const DIAGRAM_PATH_ENDPOINT_MISSING_STATUS =
  "Start or end resource was not found on this diagram outline." as const;

export type TraceInfraEvidenceDiagramVisiblePathResult =
  | {
      readonly kind: "found";
      readonly path: DiagramVisiblePathResult;
      readonly connectors: readonly DiagramConnectorVisibilitySelection[];
    }
  | { readonly kind: "ambiguous-endpoint" }
  | { readonly kind: "missing-endpoint" }
  | { readonly kind: "no-path" };

export function traceInfraEvidenceDiagramVisiblePath(
  outline: InfraEvidenceMermaidOutline,
  fromToken: string,
  toToken: string,
): TraceInfraEvidenceDiagramVisiblePathResult {
  const fromResolution = resolveDiagramOutlinePathEndpoint(fromToken, outline);
  const toResolution = resolveDiagramOutlinePathEndpoint(toToken, outline);

  if (fromResolution.kind === "ambiguous" || toResolution.kind === "ambiguous") {
    return { kind: "ambiguous-endpoint" };
  }

  if (fromResolution.kind === "missing" || toResolution.kind === "missing") {
    return { kind: "missing-endpoint" };
  }

  const path = findDiagramVisibleShortestPath(
    outline.nodes.map((node) => node.id),
    outline.edges.map((edge) => ({ from: edge.from, to: edge.to })),
    fromResolution.nodeId,
    toResolution.nodeId,
  );

  if (path == null || path.nodeIds.length === 0) {
    return { kind: "no-path" };
  }

  return {
    kind: "found",
    path,
    connectors: mapOutlinePathConnectors(outline, path),
  };
}

function mapOutlinePathConnectors(
  outline: InfraEvidenceMermaidOutline,
  path: DiagramVisiblePathResult,
): readonly DiagramConnectorVisibilitySelection[] {
  const keySet = new Set(path.edgeKeys);
  const connectors: DiagramConnectorVisibilitySelection[] = [];

  for (const edge of outline.edges) {
    const edgeKey = formatDiagramVisiblePathEdgeKey(edge.from, edge.to);

    if (!keySet.has(edgeKey)) {
      continue;
    }

    connectors.push({
      from: edge.from,
      to: edge.to,
      label: edge.label,
    });
  }

  return connectors;
}

export function readDiagramPathEndpointResolutionFailure(
  resolution: DiagramOutlinePathEndpointResolution,
): TraceInfraEvidenceDiagramVisiblePathResult | null {
  if (resolution.kind === "ambiguous") {
    return { kind: "ambiguous-endpoint" };
  }

  if (resolution.kind === "missing") {
    return { kind: "missing-endpoint" };
  }

  return null;
}