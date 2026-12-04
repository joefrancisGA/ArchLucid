import type { ArchitectureDiagramPatch } from "@/lib/architecture/architecture-diagram-patch-types";
import type {
  ArchitectureDiagramEdge,
  ArchitectureDiagramModel,
  ArchitectureDiagramNode,
} from "@/lib/architecture/architecture-diagram-types";

export type ApplyArchitectureDiagramPatchesResult = {
  readonly model: ArchitectureDiagramModel;
  readonly warnings: readonly string[];
};

function nodeIds(model: ArchitectureDiagramModel): Set<string> {
  return new Set(model.nodes.map((node) => node.id));
}

function edgeIds(model: ArchitectureDiagramModel): Set<string> {
  return new Set(model.edges.map((edge) => edge.id));
}

function fingerprintForLabel(label: string): string {
  return `patch-label:${label.trim().toLowerCase()}`;
}

export function applyArchitectureDiagramPatches(
  model: ArchitectureDiagramModel,
  patches: readonly ArchitectureDiagramPatch[],
): ApplyArchitectureDiagramPatchesResult {
  let nodes: ArchitectureDiagramNode[] = [...model.nodes];
  let edges: ArchitectureDiagramEdge[] = [...model.edges];
  const warnings: string[] = [];

  for (const patch of patches) {
    if (patch.kind === "add-node") {
      if (nodeIds({ ...model, nodes, edges }).has(patch.id)) {
        warnings.push(`Node "${patch.id}" already exists; skipped add-node.`);
        continue;
      }

      nodes = [
        ...nodes,
        {
          id: patch.id,
          label: patch.label,
          kind: patch.nodeKind,
          provenance: patch.provenance,
          removed: false,
          accepted: patch.accepted,
          entityFingerprint: fingerprintForLabel(patch.label),
        },
      ];
      continue;
    }

    if (patch.kind === "remove-node") {
      if (!nodeIds({ ...model, nodes, edges }).has(patch.id)) {
        warnings.push(`Node "${patch.id}" was not found; skipped remove-node.`);
        continue;
      }

      nodes = nodes.filter((node) => node.id !== patch.id);
      edges = edges.filter((edge) => edge.sourceId !== patch.id && edge.targetId !== patch.id);
      continue;
    }

    if (patch.kind === "relabel-node") {
      const index = nodes.findIndex((node) => node.id === patch.id);

      if (index < 0) {
        warnings.push(`Node "${patch.id}" was not found; skipped relabel-node.`);
        continue;
      }

      const existing = nodes[index]!;

      nodes = [
        ...nodes.slice(0, index),
        { ...existing, label: patch.label },
        ...nodes.slice(index + 1),
      ];
      continue;
    }

    if (patch.kind === "add-edge") {
      const ids = nodeIds({ ...model, nodes, edges });

      if (!ids.has(patch.sourceId) || !ids.has(patch.targetId)) {
        warnings.push(`Edge "${patch.id}" references missing nodes; skipped add-edge.`);
        continue;
      }

      if (edgeIds({ ...model, nodes, edges }).has(patch.id)) {
        warnings.push(`Edge "${patch.id}" already exists; skipped add-edge.`);
        continue;
      }

      edges = [
        ...edges,
        {
          id: patch.id,
          sourceId: patch.sourceId,
          targetId: patch.targetId,
          label: patch.label,
          provenance: patch.provenance,
          removed: false,
        },
      ];
      continue;
    }

    if (patch.kind === "remove-edge") {
      if (!edgeIds({ ...model, nodes, edges }).has(patch.id)) {
        warnings.push(`Edge "${patch.id}" was not found; skipped remove-edge.`);
        continue;
      }

      edges = edges.filter((edge) => edge.id !== patch.id);
    }
  }

  return {
    model: {
      ...model,
      nodes,
      edges,
    },
    warnings,
  };
}