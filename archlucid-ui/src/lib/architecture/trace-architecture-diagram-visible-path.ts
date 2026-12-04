import type { DiagramConnectorVisibilitySelection } from "@/lib/architecture/architecture-diagram-connector-visibility";
import {
  findDiagramVisibleShortestPath,
  formatDiagramVisiblePathEdgeKey,
  type DiagramVisiblePathResult,
} from "@/lib/infra-evidence/diagram-visible-path-finder";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

export type TraceArchitectureDiagramVisiblePathResult =
  | {
      readonly kind: "found";
      readonly path: DiagramVisiblePathResult;
      readonly connectors: readonly DiagramConnectorVisibilitySelection[];
    }
  | { readonly kind: "missing-endpoint" }
  | { readonly kind: "no-path" };

export function resolveArchitectureDiagramPathEndpoint(
  token: string | null | undefined,
  model: ArchitectureDiagramModel,
): string | null {
  const trimmed = token?.trim() ?? "";

  if (trimmed.length === 0) {
    return null;
  }

  const normalized = normalizeArchitectureDiagramPathToken(trimmed);
  const matches = model.nodes.filter((node) => {
    if (node.removed) {
      return false;
    }

    const candidates = [node.id, node.label].map((value) => normalizeArchitectureDiagramPathToken(value));

    return candidates.includes(normalized);
  });

  if (matches.length === 1) {
    return matches[0]!.id;
  }

  return null;
}

export function traceArchitectureDiagramVisiblePath(
  model: ArchitectureDiagramModel,
  fromToken: string,
  toToken: string,
): TraceArchitectureDiagramVisiblePathResult {
  const fromNodeId = resolveArchitectureDiagramPathEndpoint(fromToken, model);
  const toNodeId = resolveArchitectureDiagramPathEndpoint(toToken, model);

  if (fromNodeId == null || toNodeId == null) {
    return { kind: "missing-endpoint" };
  }

  const activeNodes = model.nodes.filter((node) => !node.removed);
  const activeEdges = model.edges.filter((edge) => !edge.removed);
  const path = findDiagramVisibleShortestPath(
    activeNodes.map((node) => node.id),
    activeEdges.map((edge) => ({ from: edge.sourceId, to: edge.targetId })),
    fromNodeId,
    toNodeId,
  );

  if (path == null) {
    return { kind: "no-path" };
  }

  const keySet = new Set(path.edgeKeys);
  const connectors = activeEdges
    .filter((edge) => keySet.has(formatDiagramVisiblePathEdgeKey(edge.sourceId, edge.targetId)))
    .map((edge) => ({
      from: edge.sourceId,
      to: edge.targetId,
      label: edge.label,
    }));

  return { kind: "found", path, connectors };
}

function normalizeArchitectureDiagramPathToken(value: string): string {
  return value.trim().toLowerCase().replace(/[^a-z0-9]+/g, "");
}