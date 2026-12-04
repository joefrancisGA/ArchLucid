import type { EnterpriseStatusKind } from "@/lib/design-tokens";
import { DIAGRAM_INFRASTRUCTURE_MATCH_KINDS } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-types";

export type DiagramReconcileOverlayMatch = {
  readonly nodeId: string;
  readonly matchKind: string;
};

export type DiagramReconcileOverlayStyle = {
  readonly statusKind: EnterpriseStatusKind;
  readonly stroke: string;
  readonly strokeWidth: string;
  readonly strokeDasharray: string | null;
};

function overlayStyle(
  statusKind: EnterpriseStatusKind,
  stroke: string,
  strokeWidth: string,
  strokeDasharray: string | null = null,
): DiagramReconcileOverlayStyle {
  return { statusKind, stroke, strokeWidth, strokeDasharray };
}

export function resolveDiagramReconcileOverlayStyle(matchKind: string): DiagramReconcileOverlayStyle {
  switch (matchKind) {
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.confirmed:
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.exact:
      return overlayStyle("ready", "var(--al-status-ready-fg)", "3");
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.probable:
      return overlayStyle("in-progress", "var(--al-accent-interactive)", "3");
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.possible:
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.unknown:
      return overlayStyle("neutral", "var(--al-status-neutral-fg)", "2");
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.diagramOnly:
      return overlayStyle("needs-attention", "var(--al-status-warn-fg)", "3", "6 4");
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.infrastructureOnly:
      return overlayStyle("needs-attention", "var(--al-status-warn-fg)", "3", "6 4");
    case DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.conflict:
      return overlayStyle("blocked", "var(--al-status-blocked-fg)", "4");
    default:
      return overlayStyle("neutral", "var(--al-status-neutral-fg)", "2");
  }
}

export function findDiagramReconcileOverlayMatch(
  matches: readonly DiagramReconcileOverlayMatch[],
  nodeId: string,
): DiagramReconcileOverlayMatch | null {
  return matches.find((match) => match.nodeId === nodeId) ?? null;
}
