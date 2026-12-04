"use client";

import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { DIAGRAM_RECONCILE_OVERLAY_LEGEND_ENTRIES } from "@/lib/infra-evidence/diagram-reconcile-overlay-legend";
import { cn } from "@/lib/utils";

export type InfraEvidenceDiagramReconcileMatchLegendProps = {
  readonly className?: string;
  readonly testId?: string;
};

export function InfraEvidenceDiagramReconcileMatchLegend(
  props: InfraEvidenceDiagramReconcileMatchLegendProps,
): React.JSX.Element {
  return (
    <div
      className={props.className}
      data-testid={props.testId ?? "infra-diagram-reconcile-match-legend"}
      aria-label="Inventory correspondence match legend"
    >
      <p className={cn("m-0 mb-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Inventory match outlines use status colors on node borders only. Fill colors are unchanged.
      </p>
      <ul className={cn("m-0 grid list-none gap-2 p-0 sm:grid-cols-2", OPERATOR_TYPOGRAPHY.helper)}>
        {DIAGRAM_RECONCILE_OVERLAY_LEGEND_ENTRIES.map((entry) => (
          <li key={entry.matchKind} className="flex flex-wrap items-start gap-2">
            <StatusTag kind={entry.statusKind} label={entry.label} />
            <span className="text-al-text-secondary">{entry.helper}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}