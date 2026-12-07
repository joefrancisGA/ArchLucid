import type { ArchitectureDiagramPatch } from "@/lib/architecture/architecture-diagram-patch-types";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

export type ProposeArchitectureDiagramPatchesResult = {
  readonly patches: readonly ArchitectureDiagramPatch[];
  readonly warnings: readonly string[];
};

function findNodeIdByLabel(model: ArchitectureDiagramModel, label: string): string | null {
  const normalized = label.trim().toLowerCase();

  for (const node of model.nodes) {
    if (node.removed) {
      continue;
    }

    if (node.label.trim().toLowerCase() === normalized) {
      return node.id;
    }
  }

  return null;
}

function nextPatchNodeId(model: ArchitectureDiagramModel, label: string): string {
  const base = `patch-${label.trim().toLowerCase().replace(/[^a-z0-9]+/g, "-")}`.replace(/^-+|-+$/g, "");

  if (base.length === 0) {
    return `patch-node-${model.nodes.length + 1}`;
  }

  let candidate = base;
  let suffix = 1;
  const ids = new Set(model.nodes.map((node) => node.id));

  while (ids.has(candidate)) {
    candidate = `${base}-${suffix}`;
    suffix += 1;
  }

  return candidate;
}

function parseConnectLine(prompt: string, model: ArchitectureDiagramModel): ArchitectureDiagramPatch[] {
  const match = prompt.match(/connect\s+(.+?)\s+to\s+(.+)/i);

  if (match === null) {
    return [];
  }

  const sourceLabel = match[1]?.trim() ?? "";
  const targetLabel = match[2]?.trim() ?? "";
  const sourceId = findNodeIdByLabel(model, sourceLabel);
  const targetId = findNodeIdByLabel(model, targetLabel);

  if (sourceId === null || targetId === null) {
    return [];
  }

  return [
    {
      kind: "add-edge",
      id: `patch-edge-${sourceId}-${targetId}`,
      sourceId,
      targetId,
      label: "",
      provenance: "inferred",
      accepted: false,
    },
  ];
}

function parseAddLine(prompt: string, model: ArchitectureDiagramModel): ArchitectureDiagramPatch[] {
  const match = prompt.match(/add\s+(?:a\s+)?(.+)/i);

  if (match === null) {
    return [];
  }

  const label = match[1]?.trim() ?? "";

  if (label.length === 0) {
    return [];
  }

  const id = nextPatchNodeId(model, label);

  return [
    {
      kind: "add-node",
      id,
      label,
      nodeKind: "system",
      provenance: "inferred",
      accepted: false,
    },
  ];
}

function parseAddAndConnectLine(prompt: string, model: ArchitectureDiagramModel): ArchitectureDiagramPatch[] {
  const match = prompt.match(
    /add\s+(?:a\s+)?(.+?)\s+and\s+connect\s+(?:it|that)\s+to\s+(?:the\s+)?(.+)/i,
  );

  if (match === null) {
    return [];
  }

  const newLabel = match[1]?.trim() ?? "";
  const targetLabel = match[2]?.trim() ?? "";

  if (newLabel.length === 0 || targetLabel.length === 0) {
    return [];
  }

  const addPatches = parseAddLine(`add ${newLabel}`, model);

  if (addPatches.length === 0) {
    return [];
  }

  const addNode = addPatches[0];

  if (addNode === undefined || addNode.kind !== "add-node") {
    return [];
  }

  const targetId = findNodeIdByLabel(model, targetLabel);

  if (targetId === null) {
    return addPatches;
  }

  return [
    ...addPatches,
    {
      kind: "add-edge",
      id: `patch-edge-${addNode.id}-${targetId}`,
      sourceId: addNode.id,
      targetId,
      label: "",
      provenance: "inferred",
      accepted: false,
    },
  ];
}

function parseRemoveLine(prompt: string, model: ArchitectureDiagramModel): ArchitectureDiagramPatch[] {
  const match = prompt.match(/remove\s+(.+)/i);

  if (match === null) {
    return [];
  }

  const label = match[1]?.trim() ?? "";
  const id = findNodeIdByLabel(model, label);

  if (id === null) {
    return [];
  }

  return [
    {
      kind: "remove-node",
      id,
      provenance: "inferred",
      accepted: false,
    },
  ];
}

/** Simulator / offline parser for NL diagram patches (DAU-09). */
export function proposeArchitectureDiagramPatchesFromText(
  prompt: string,
  model: ArchitectureDiagramModel,
): ProposeArchitectureDiagramPatchesResult {
  const trimmed = prompt.trim();

  if (trimmed.length === 0) {
    return { patches: [], warnings: [] };
  }

  if (/```mermaid/i.test(trimmed)) {
    return {
      patches: [],
      warnings: ["Mermaid output is not stored as diagram source of truth. Describe a change in plain language."],
    };
  }

  const compoundPatches = parseAddAndConnectLine(trimmed, model);

  if (compoundPatches.length > 0) {
    return { patches: compoundPatches, warnings: [] };
  }

  const connectPatches = parseConnectLine(trimmed, model);

  if (connectPatches.length > 0) {
    return { patches: connectPatches, warnings: [] };
  }

  const removePatches = parseRemoveLine(trimmed, model);

  if (removePatches.length > 0) {
    return { patches: removePatches, warnings: [] };
  }

  const addPatches = parseAddLine(trimmed, model);

  if (addPatches.length > 0) {
    return { patches: addPatches, warnings: [] };
  }

  return {
    patches: [],
    warnings: ["Could not map that sentence to a patch. Try “add …”, “remove …”, or “connect A to B”."],
  };
}