import type {
  ArchitectureDiagramEdge,
  ArchitectureDiagramModel,
  ArchitectureDiagramNode,
} from "@/lib/architecture/architecture-diagram-types";

export type ArchitectureDiagramMergeConflict = {
  readonly id: string;
  readonly userLabel: string;
  readonly incomingLabel: string;
};

export type MergeArchitectureDiagramVersionsResult = {
  readonly merged: ArchitectureDiagramModel;
  readonly userOnlyNodeIds: readonly string[];
  readonly incomingOnlyNodeIds: readonly string[];
  readonly conflicts: readonly ArchitectureDiagramMergeConflict[];
};

function normalizeLabel(label: string): string {
  return label.trim().toLowerCase();
}

function nodeById(nodes: readonly ArchitectureDiagramNode[]): Map<string, ArchitectureDiagramNode> {
  const map = new Map<string, ArchitectureDiagramNode>();

  for (const node of nodes) {
    map.set(node.id, node);
  }

  return map;
}

function mergeEdges(
  userEdges: readonly ArchitectureDiagramEdge[],
  incomingEdges: readonly ArchitectureDiagramEdge[],
  mergedNodeIds: Set<string>,
): ArchitectureDiagramEdge[] {
  const byId = new Map<string, ArchitectureDiagramEdge>();

  for (const edge of userEdges) {
    if (mergedNodeIds.has(edge.sourceId) && mergedNodeIds.has(edge.targetId)) {
      byId.set(edge.id, edge);
    }
  }

  for (const edge of incomingEdges) {
    if (!mergedNodeIds.has(edge.sourceId) || !mergedNodeIds.has(edge.targetId)) {
      continue;
    }

    if (!byId.has(edge.id)) {
      byId.set(edge.id, { ...edge, provenance: "inferred" });
    }
  }

  return [...byId.values()];
}

export function mergeArchitectureDiagramVersions(input: {
  readonly user: ArchitectureDiagramModel;
  readonly incoming: ArchitectureDiagramModel;
}): MergeArchitectureDiagramVersionsResult {
  const userNodes = input.user.nodes.filter((node) => !node.removed);
  const incomingNodes = input.incoming.nodes.filter((node) => !node.removed);
  const userMap = nodeById(userNodes);
  const incomingMap = nodeById(incomingNodes);
  const mergedNodes: ArchitectureDiagramNode[] = [];
  const conflicts: ArchitectureDiagramMergeConflict[] = [];
  const userOnlyNodeIds: string[] = [];
  const incomingOnlyNodeIds: string[] = [];
  const seenLabels = new Map<string, string>();

  for (const userNode of userNodes) {
    mergedNodes.push(userNode);
    seenLabels.set(normalizeLabel(userNode.label), userNode.id);
  }

  for (const incomingNode of incomingNodes) {
    if (userMap.has(incomingNode.id)) {
      const userNode = userMap.get(incomingNode.id)!;

      if (normalizeLabel(userNode.label) !== normalizeLabel(incomingNode.label)) {
        conflicts.push({
          id: incomingNode.id,
          userLabel: userNode.label,
          incomingLabel: incomingNode.label,
        });
      }

      continue;
    }

    const labelKey = normalizeLabel(incomingNode.label);
    const existingId = seenLabels.get(labelKey);

    if (existingId !== undefined) {
      continue;
    }

    incomingOnlyNodeIds.push(incomingNode.id);
    mergedNodes.push({
      ...incomingNode,
      provenance: "inferred",
      accepted: false,
    });
    seenLabels.set(labelKey, incomingNode.id);
  }

  const incomingLabelKeys = new Set<string>(
    incomingNodes.map((node) => normalizeLabel(node.label)),
  );

  for (const userNode of userNodes) {
    const userLabelKey = normalizeLabel(userNode.label);

    // Nodes are de-duped by normalized label earlier, so a user node is "represented"
    // by incoming if either the same id exists, or an incoming node shares its label.
    if (!incomingMap.has(userNode.id) && !incomingLabelKeys.has(userLabelKey)) {
      userOnlyNodeIds.push(userNode.id);
    }
  }

  const mergedNodeIds = new Set(mergedNodes.map((node) => node.id));

  return {
    merged: {
      ...input.user,
      nodes: mergedNodes,
      edges: mergeEdges(input.user.edges, input.incoming.edges, mergedNodeIds),
    },
    userOnlyNodeIds,
    incomingOnlyNodeIds,
    conflicts,
  };
}

/** Applies explicit operator choices for label conflicts (default merge keeps user labels). */
export function applyIncomingLabelResolutionsToMergedModel(
  merged: ArchitectureDiagramModel,
  conflicts: readonly ArchitectureDiagramMergeConflict[],
  takeIncomingConflictIds: readonly string[],
): ArchitectureDiagramModel {
  if (takeIncomingConflictIds.length === 0 || conflicts.length === 0) {
    return merged;
  }

  const takeIncoming = new Set(takeIncomingConflictIds);
  const incomingLabelById = new Map(
    conflicts
      .filter((conflict) => takeIncoming.has(conflict.id))
      .map((conflict) => [conflict.id, conflict.incomingLabel] as const),
  );

  if (incomingLabelById.size === 0) {
    return merged;
  }

  return {
    ...merged,
    nodes: merged.nodes.map((node) => {
      const incomingLabel = incomingLabelById.get(node.id);

      if (incomingLabel === undefined) {
        return node;
      }

      return {
        ...node,
        label: incomingLabel,
      };
    }),
  };
}