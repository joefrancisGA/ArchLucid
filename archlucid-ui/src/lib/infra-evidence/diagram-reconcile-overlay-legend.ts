import type { EnterpriseStatusKind } from "@/lib/design-tokens";
import { DIAGRAM_INFRASTRUCTURE_MATCH_KINDS } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-types";
import { formatDiagramReconcileMatchKindLabel } from "@/lib/infra-evidence/diagram-reconcile-match-kind-display";
import { resolveDiagramReconcileOverlayStyle } from "@/lib/infra-evidence/diagram-reconcile-overlay";

export type DiagramReconcileOverlayLegendEntry = {
  readonly matchKind: string;
  readonly statusKind: EnterpriseStatusKind;
  readonly label: string;
  readonly helper: string;
};

export const DIAGRAM_RECONCILE_OVERLAY_AI_MAY_EXPLAIN_HELPER =
  "AI may explain Possible or Unknown rows only." as const;

/** MatchKind → status kind mapping documented for operators (border outlines, not fill). */
export const DIAGRAM_RECONCILE_OVERLAY_LEGEND_ENTRIES: readonly DiagramReconcileOverlayLegendEntry[] = [
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.exact,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.exact).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.exact),
    helper: "Ready status outline — stored exact correspondence.",
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.probable,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.probable).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.probable),
    helper: "In-progress outline — probable correspondence.",
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.possible,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.possible).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.possible),
    helper: DIAGRAM_RECONCILE_OVERLAY_AI_MAY_EXPLAIN_HELPER,
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.unknown,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.unknown).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.unknown),
    helper: DIAGRAM_RECONCILE_OVERLAY_AI_MAY_EXPLAIN_HELPER,
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.diagramOnly,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.diagramOnly).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.diagramOnly),
    helper: "Needs-attention dashed outline — diagram item without inventory match.",
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.infrastructureOnly,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.infrastructureOnly).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.infrastructureOnly),
    helper: "Needs-attention dashed outline — inventory resource not on this diagram.",
  },
  {
    matchKind: DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.conflict,
    statusKind: resolveDiagramReconcileOverlayStyle(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.conflict).statusKind,
    label: formatDiagramReconcileMatchKindLabel(DIAGRAM_INFRASTRUCTURE_MATCH_KINDS.conflict),
    helper: "Blocked outline — not a green confirmed match.",
  },
];