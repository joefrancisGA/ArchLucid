import { BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL } from "@/lib/graph-buyer-trail-relationship-copy";
import { buyerTrailEdgeDisplayPhrase } from "@/lib/graph-mapper";
import type { GraphEdgeVm, GraphNodeVm, GraphViewModel } from "@/types/graph";

function buildAdjacency(graph: GraphViewModel): Map<string, string[]> {
  const adjacency = new Map<string, string[]>();

  for (const node of graph.nodes) {
    adjacency.set(node.id, []);
  }

  for (const edge of graph.edges) {
    const sourceNeighbors = adjacency.get(edge.source) ?? [];
    sourceNeighbors.push(edge.target);
    adjacency.set(edge.source, sourceNeighbors);

    const targetNeighbors = adjacency.get(edge.target) ?? [];
    targetNeighbors.push(edge.source);
    adjacency.set(edge.target, targetNeighbors);
  }

  return adjacency;
}

function collectReachable(startId: string, adjacency: Map<string, string[]>): Set<string> {
  const visited = new Set<string>();
  const queue: string[] = [startId];

  while (queue.length > 0) {
    const current = queue.shift();

    if (current === undefined || visited.has(current)) {
      continue;
    }

    visited.add(current);

    for (const neighbor of adjacency.get(current) ?? []) {
      if (!visited.has(neighbor)) {
        queue.push(neighbor);
      }
    }
  }

  return visited;
}

/** Nodes on paths between the selected node and the review node, if both exist. */
export function resolveBuyerTrailPathNodeIds(
  graph: GraphViewModel,
  selectedNodeId: string,
): Set<string> | null {
  const trimmed = selectedNodeId.trim();

  if (trimmed.length === 0) {
    return null;
  }

  const reviewPackageNode = graph.nodes.find((node) => node.type === "GoldenManifest");

  if (reviewPackageNode === undefined) {
    return null;
  }

  const adjacency = buildAdjacency(graph);
  const fromSelected = collectReachable(trimmed, adjacency);
  const fromReviewPackage = collectReachable(reviewPackageNode.id, adjacency);
  const intersection = new Set<string>();

  for (const nodeId of fromSelected) {
    if (fromReviewPackage.has(nodeId)) {
      intersection.add(nodeId);
    }
  }

  if (intersection.size === 0) {
    return new Set([trimmed, reviewPackageNode.id]);
  }

  return intersection;
}

export function filterGraphViewModelToNodeIds(
  graph: GraphViewModel,
  nodeIds: Set<string>,
): GraphViewModel {
  const nodes = graph.nodes.filter((node) => nodeIds.has(node.id));
  const edges = graph.edges.filter(
    (edge) => nodeIds.has(edge.source) && nodeIds.has(edge.target),
  );

  return { nodes, edges };
}

export function graphNodeLabelForPanel(node: GraphNodeVm): string {
  const label = node.label.trim();

  if (label.length > 0) {
    return label;
  }

  return node.type;
}

export type BuyerTrailBreadcrumbSegment = {
  readonly nodeTypeLabel: string;
  /** Omitted on the first segment; prose label for the hop from the previous node. */
  readonly relationshipFromPrevious: string | null;
};

function buyerTrailBreadcrumbLabel(nodeType: string): string {
  switch (nodeType) {
    case "Finding":
      return "Finding";
    case "Decision":
      return "Decision";
    case "GoldenManifest":
      return "Review";
    case "Artifact":
      return "Evidence";
    case "PolicyPack":
    case "Policy":
      return "Policy";
    case "Component":
      return "Component";
    case "Approval":
      return "Approval";
    case "Audit":
    case "AuditEvent":
      return "Audit";
    default:
      return nodeType.trim().length > 0 ? nodeType : "Node";
  }
}

function resolveBuyerTrailPathNodeIdChain(
  graph: GraphViewModel,
  selectedNodeId: string,
): readonly string[] {
  const trimmed = selectedNodeId.trim();

  if (trimmed.length === 0) {
    return [];
  }

  const selected = graph.nodes.find((node) => node.id === trimmed);

  if (selected === undefined) {
    return [];
  }

  const reviewPackageNode = graph.nodes.find((node) => node.type === "GoldenManifest");

  if (reviewPackageNode === undefined || reviewPackageNode.id === trimmed) {
    return [trimmed];
  }

  const adjacency = buildAdjacency(graph);
  const parent = new Map<string, string | null>();
  const queue: string[] = [trimmed];
  parent.set(trimmed, null);
  let reachedReview = false;

  while (queue.length > 0) {
    const current = queue.shift();

    if (current === undefined) {
      break;
    }

    if (current === reviewPackageNode.id) {
      reachedReview = true;
      break;
    }

    for (const neighbor of adjacency.get(current) ?? []) {
      if (parent.has(neighbor)) {
        continue;
      }

      parent.set(neighbor, current);
      queue.push(neighbor);
    }
  }

  if (reachedReview) {
    const pathIds: string[] = [];
    let cursor: string | null = reviewPackageNode.id;

    while (cursor !== null) {
      pathIds.push(cursor);
      cursor = parent.get(cursor) ?? null;
    }

    pathIds.reverse();

    return pathIds;
  }

  return [trimmed, reviewPackageNode.id];
}

function findEdgeBetween(graph: GraphViewModel, fromId: string, toId: string): GraphEdgeVm | undefined {
  return (
    graph.edges.find((edge) => edge.source === fromId && edge.target === toId)
    ?? graph.edges.find((edge) => edge.source === toId && edge.target === fromId)
  );
}

function buyerTrailRelationshipLabelForEdge(edge: GraphEdgeVm | undefined): string {
  if (edge === undefined) {
    return BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL;
  }

  const phrase = buyerTrailEdgeDisplayPhrase(edge.type).trim();

  if (phrase.length === 0 || phrase === "Relationship was not stored") {
    return BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL;
  }

  return phrase.endsWith(".") ? phrase : `${phrase}.`;
}

function collapseBuyerTrailSegmentsByNodeType(
  segments: readonly BuyerTrailBreadcrumbSegment[],
): BuyerTrailBreadcrumbSegment[] {
  const collapsed: BuyerTrailBreadcrumbSegment[] = [];

  for (const segment of segments) {
    const previous = collapsed[collapsed.length - 1];

    if (previous !== undefined && previous.nodeTypeLabel === segment.nodeTypeLabel) {
      continue;
    }

    collapsed.push(segment);
  }

  return collapsed;
}

/** Trail segments include stored or omission relationship labels between node types. */
export function resolveBuyerTrailPathBreadcrumbSegments(
  graph: GraphViewModel,
  selectedNodeId: string,
): BuyerTrailBreadcrumbSegment[] {
  const pathIds = resolveBuyerTrailPathNodeIdChain(graph, selectedNodeId);

  if (pathIds.length === 0) {
    return [];
  }

  const segments: BuyerTrailBreadcrumbSegment[] = [];

  for (let index = 0; index < pathIds.length; index++) {
    const nodeId = pathIds[index]!;
    const node = graph.nodes.find((candidate) => candidate.id === nodeId);

    if (node === undefined) {
      continue;
    }

    const relationshipFromPrevious =
      index === 0
        ? null
        : buyerTrailRelationshipLabelForEdge(
            findEdgeBetween(graph, pathIds[index - 1]!, nodeId),
          );

    segments.push({
      nodeTypeLabel: buyerTrailBreadcrumbLabel(node.type),
      relationshipFromPrevious,
    });
  }

  return collapseBuyerTrailSegmentsByNodeType(segments);
}

export function formatBuyerTrailPathBreadcrumbLine(segments: readonly BuyerTrailBreadcrumbSegment[]): string {
  if (segments.length === 0) {
    return "";
  }

  const parts: string[] = [segments[0]!.nodeTypeLabel];

  for (let index = 1; index < segments.length; index++) {
    const segment = segments[index]!;

    parts.push(segment.relationshipFromPrevious ?? BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL);
    parts.push(segment.nodeTypeLabel);
  }

  return parts.join(" → ");
}

/**
 * Short inspector trail from the selected node toward the Finalized review record.
 * Uses BFS so the breadcrumb stays a linear path, not the full path intersection set.
 */
export function resolveBuyerTrailPathBreadcrumb(
  graph: GraphViewModel,
  selectedNodeId: string,
): string[] {
  return resolveBuyerTrailPathBreadcrumbSegments(graph, selectedNodeId).map(
    (segment) => segment.nodeTypeLabel,
  );
}
