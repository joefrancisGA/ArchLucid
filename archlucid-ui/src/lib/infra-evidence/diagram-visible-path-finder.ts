export type DiagramVisiblePathEdge = {
  readonly from: string;
  readonly to: string;
  readonly isLayoutOnly?: boolean;
};

export type DiagramVisiblePathResult = {
  readonly nodeIds: readonly string[];
  readonly edgeKeys: readonly string[];
};

export function formatDiagramVisiblePathEdgeKey(fromNodeId: string, toNodeId: string): string {
  const from = fromNodeId.trim();
  const to = toNodeId.trim();
  const ordered = from.localeCompare(to) <= 0 ? [from, to] : [to, from];

  return `${ordered[0]}::${ordered[1]}`;
}

export function findDiagramVisibleShortestPath(
  nodeIds: readonly string[],
  edges: readonly DiagramVisiblePathEdge[],
  fromNodeId: string | null | undefined,
  toNodeId: string | null | undefined,
): DiagramVisiblePathResult | null {
  const start = fromNodeId?.trim() ?? "";
  const end = toNodeId?.trim() ?? "";

  if (start.length === 0 || end.length === 0) {
    return null;
  }

  if (start === end) {
    return { nodeIds: [start], edgeKeys: [] };
  }

  const allowedNodes = new Set(nodeIds.map((id) => id.trim()).filter((id) => id.length > 0));

  if (!allowedNodes.has(start) || !allowedNodes.has(end)) {
    return null;
  }

  const adjacency = new Map<string, Array<{ readonly neighbor: string; readonly edgeKey: string }>>();

  for (const edge of edges) {
    if (edge.isLayoutOnly === true) {
      continue;
    }

    const from = edge.from.trim();
    const to = edge.to.trim();

    if (from.length === 0 || to.length === 0) {
      continue;
    }

    if (!allowedNodes.has(from) || !allowedNodes.has(to)) {
      continue;
    }

    const edgeKey = formatDiagramVisiblePathEdgeKey(from, to);
    addNeighbor(adjacency, from, to, edgeKey);
    addNeighbor(adjacency, to, from, edgeKey);
  }

  if (!adjacency.has(start)) {
    return null;
  }

  const queue: string[] = [start];
  const parentNode = new Map<string, string | null>([[start, null]]);
  const parentEdgeKey = new Map<string, string | null>([[start, null]]);
  const visited = new Set<string>([start]);

  while (queue.length > 0) {
    const current = queue.shift();

    if (current == null) {
      continue;
    }

    if (current === end) {
      return buildDiagramVisiblePathResult(end, parentNode, parentEdgeKey);
    }

    const neighbors = adjacency.get(current) ?? [];

    for (const entry of neighbors) {
      if (visited.has(entry.neighbor)) {
        continue;
      }

      visited.add(entry.neighbor);
      parentNode.set(entry.neighbor, current);
      parentEdgeKey.set(entry.neighbor, entry.edgeKey);
      queue.push(entry.neighbor);
    }
  }

  return null;
}

function addNeighbor(
  adjacency: Map<string, Array<{ readonly neighbor: string; readonly edgeKey: string }>>,
  from: string,
  to: string,
  edgeKey: string,
): void {
  const existing = adjacency.get(from);

  if (existing == null) {
    adjacency.set(from, [{ neighbor: to, edgeKey }]);
    return;
  }

  existing.push({ neighbor: to, edgeKey });
}

function buildDiagramVisiblePathResult(
  end: string,
  parentNode: ReadonlyMap<string, string | null>,
  parentEdgeKey: ReadonlyMap<string, string | null>,
): DiagramVisiblePathResult {
  const nodes: string[] = [];
  const edgeKeys: string[] = [];
  let walk: string | null = end;

  while (walk != null) {
    nodes.push(walk);
    walk = parentNode.get(walk) ?? null;
  }

  nodes.reverse();

  for (let index = 1; index < nodes.length; index += 1) {
    const child = nodes[index] ?? "";
    const edgeKey = parentEdgeKey.get(child);

    if (edgeKey != null && edgeKey.length > 0) {
      edgeKeys.push(edgeKey);
    }
  }

  return { nodeIds: nodes, edgeKeys };
}