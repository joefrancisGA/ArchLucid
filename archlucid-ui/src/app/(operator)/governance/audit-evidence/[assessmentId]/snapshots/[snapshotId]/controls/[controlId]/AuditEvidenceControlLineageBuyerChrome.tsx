"use client";

import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";

import { AuditEvidenceControlLineageSourcesOrientationStrip } from "./AuditEvidenceControlLineageSourcesOrientationStrip";

/** Buyer default: mount Sources follow-ups after control lineage body (COO / GOO). */
export function AuditEvidenceControlLineageBuyerChrome(): React.JSX.Element | null {
  if (!isBuyerPolishedOperatorShellEnv()) {
    return null;
  }

  return (
    <div className="px-4 text-left" data-testid="audit-evidence-control-lineage-orientation-bottom">
      <AuditEvidenceControlLineageSourcesOrientationStrip />
    </div>
  );
}