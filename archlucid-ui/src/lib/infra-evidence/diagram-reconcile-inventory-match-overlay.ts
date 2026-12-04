import {
  normalizeDiagramFocusToken,
  resolveInventoryDiagramClickFocusId,
} from "@/lib/architecture/architecture-diagram-click-focus";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";
import type { DiagramInfrastructureCorrespondenceRow } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-types";
import { DIAGRAM_INFRASTRUCTURE_MATCH_KINDS } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-types";
import {
  findDiagramReconcileOverlayMatch,
  resolveDiagramReconcileOverlayStyle,
  type DiagramReconcileOverlayMatch,
  type DiagramReconcileOverlayStyle,
} from "@/lib/infra-evidence/diagram-reconcile-overlay";

export type DiagramReconcileOverlayNodeBinding = {
  readonly diagramNodeId: string;
  readonly normalizedNodeId: string;
  readonly matchKind: string;
  readonly correspondenceId: string;
  readonly row: DiagramInfrastructureCorrespondenceRow;
};

export function resolveDiagramNodeIdOnOutline(
  diagramNodeId: string,
  outline: InfraEvidenceMermaidOutline,
): string | null {
  const normalizedTarget = normalizeDiagramFocusToken(diagramNodeId);

  if (normalizedTarget.length === 0) {
    return null;
  }

  for (const node of outline.nodes) {
    if (normalizeDiagramFocusToken(node.id) === normalizedTarget) {
      return node.id;
    }

    const seedNodeId = node.seedNodeId?.trim() ?? "";

    if (seedNodeId.length > 0 && normalizeDiagramFocusToken(seedNodeId) === normalizedTarget) {
      return node.id;
    }
  }

  return null;
}

export function buildDiagramReconcileOverlayBindings(
  rows: readonly DiagramInfrastructureCorrespondenceRow[],
  outline: InfraEvidenceMermaidOutline | null | undefined,
): DiagramReconcileOverlayNodeBinding[] {
  if (outline == null) {
    return [];
  }

  const bindings: DiagramReconcileOverlayNodeBinding[] = [];
  const seenNodeIds = new Set<string>();

  for (const row of rows) {
    const storedNodeId = row.diagramNodeId?.trim() ?? "";

    if (storedNodeId.length === 0) {
      continue;
    }

    const resolvedId = resolveDiagramNodeIdOnOutline(storedNodeId, outline);

    if (resolvedId === null) {
      continue;
    }

    const normalizedNodeId = normalizeDiagramFocusToken(resolvedId);

    if (seenNodeIds.has(normalizedNodeId)) {
      continue;
    }

    seenNodeIds.add(normalizedNodeId);
    bindings.push({
      diagramNodeId: resolvedId,
      normalizedNodeId,
      matchKind: row.matchKind?.trim() ?? "",
      correspondenceId: row.correspondenceId,
      row,
    });
  }

  return bindings;
}

export function buildDiagramReconcileOverlayMatchesFromRows(
  rows: readonly DiagramInfrastructureCorrespondenceRow[],
  outline: InfraEvidenceMermaidOutline | null | undefined,
): DiagramReconcileOverlayMatch[] {
  return buildDiagramReconcileOverlayBindings(rows, outline).map((binding) => ({
    nodeId: binding.diagramNodeId,
    matchKind: binding.matchKind,
  }));
}

export function findDiagramReconcileOverlayBinding(
  bindings: readonly DiagramReconcileOverlayNodeBinding[],
  nodeId: string,
): DiagramReconcileOverlayNodeBinding | null {
  const normalized = normalizeDiagramFocusToken(nodeId);

  return bindings.find((binding) => binding.normalizedNodeId === normalized) ?? null;
}

export function isDiagramReconcileOverlayNavigableMatchKind(matchKind: string): boolean {
  const normalized = matchKind.trim();

  return normalized === DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.conflict
    || normalized === DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.diagramOnly;
}

export type DiagramReconcileInventoryMatchOverlayDefaultInput = {
  readonly mermaidMode: string;
  readonly correspondenceIdInUrl: boolean;
  readonly diagMatchUrlParam: boolean | null;
};

export function resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled(
  input: DiagramReconcileInventoryMatchOverlayDefaultInput,
): boolean {
  if (input.diagMatchUrlParam !== null) {
    return input.diagMatchUrlParam;
  }

  if (input.correspondenceIdInUrl) {
    return true;
  }

  const mode = input.mermaidMode.trim().toLowerCase();

  if (mode === "full") {
    return false;
  }

  if (mode === "executive" || mode === "network" || mode === "identity" || mode === "data") {
    return true;
  }

  return false;
}

export function applyDiagramReconcileOverlayStyleToShape(
  shape: SVGElement,
  style: DiagramReconcileOverlayStyle,
): void {
  shape.style.setProperty("stroke", style.stroke, "important");
  shape.style.setProperty("stroke-width", style.strokeWidth, "important");

  if (style.strokeDasharray !== null && style.strokeDasharray.length > 0) {
    shape.style.setProperty("stroke-dasharray", style.strokeDasharray, "important");
  } else {
    shape.style.removeProperty("stroke-dasharray");
  }
}

export function resolveDiagramReconcileOverlayBindingForDomNode(
  bindings: readonly DiagramReconcileOverlayNodeBinding[],
  domNodeId: string,
  outline: InfraEvidenceMermaidOutline | null | undefined,
): DiagramReconcileOverlayNodeBinding | null {
  const matches = bindings.map((binding) => ({
    nodeId: binding.diagramNodeId,
    matchKind: binding.matchKind,
  }));
  const storedId = domNodeId.trim();

  if (storedId.length === 0) {
    return null;
  }

  const direct = findDiagramReconcileOverlayMatch(matches, storedId);

  if (direct !== null) {
    return findDiagramReconcileOverlayBinding(bindings, direct.nodeId);
  }

  if (outline == null) {
    return null;
  }

  const resolved = resolveDiagramNodeIdOnOutline(storedId, outline);

  if (resolved === null) {
    return null;
  }

  return findDiagramReconcileOverlayBinding(bindings, resolved);
}

export function clearDiagramReconcileOverlayPaint(svg: SVGSVGElement): void {
  for (const node of svg.querySelectorAll("g.node[data-reconcile-overlay='true']")) {
    node.removeAttribute("data-reconcile-overlay");
    node.querySelectorAll<SVGElement>("rect, polygon, circle, ellipse, path").forEach((shape) => {
      shape.style.removeProperty("stroke");
      shape.style.removeProperty("stroke-width");
      shape.style.removeProperty("stroke-dasharray");
    });
    node.removeAttribute("title");
  }
}

export function paintDiagramReconcileOverlayOnSvg(
  svg: SVGSVGElement,
  bindings: readonly DiagramReconcileOverlayNodeBinding[],
  outline: InfraEvidenceMermaidOutline | null | undefined,
  enabled: boolean,
  titleForRow: (row: DiagramInfrastructureCorrespondenceRow) => string,
): void {
  clearDiagramReconcileOverlayPaint(svg);

  if (!enabled || bindings.length === 0) {
    return;
  }

  for (const node of svg.querySelectorAll("g.node")) {
    const rawId = node.getAttribute("id")?.replace(/^node-/u, "") ?? "";
    const titleText = node.querySelector("title")?.textContent ?? "";
    const logicalId = resolveInventoryDiagramClickFocusId(rawId, titleText, outline);
    const binding = findDiagramReconcileOverlayBinding(bindings, logicalId);

    if (binding === null) {
      continue;
    }

    const style = resolveDiagramReconcileOverlayStyle(binding.matchKind);
    node.setAttribute("data-reconcile-overlay", "true");
    node.setAttribute("title", titleForRow(binding.row));
    node.querySelectorAll<SVGElement>("rect, polygon, circle, ellipse, path").forEach((shape) => {
      applyDiagramReconcileOverlayStyleToShape(shape, style);
    });
  }
}