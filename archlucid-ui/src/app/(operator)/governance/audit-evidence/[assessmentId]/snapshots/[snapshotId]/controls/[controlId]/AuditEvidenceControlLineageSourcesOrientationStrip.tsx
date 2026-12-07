"use client";

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import {
  EvidenceOrientationClaimAndSourcesStrip,
} from "@/components/evidence-orientation/EvidenceOrientationClaimAndSourcesStrip";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  AUDIT_EVIDENCE_CONTROL_LINEAGE_FOLLOW_UPS_TITLE,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_SOURCES_INTRO,
  auditEvidenceSourcesForProductLine,
} from "@/lib/audit-evidence-evidence-copy";

/** Sources-only follow-ups for control chain of custody buyer-polished shell (COO / GOO). */
export function AuditEvidenceControlLineageSourcesOrientationStrip(): React.JSX.Element {
  const { productLine } = useProductLine();

  return (
    <EvidenceOrientationClaimAndSourcesStrip
      slug="audit-evidence-control-lineage"
      sourcesTestId="audit-evidence-control-lineage-sources"
      sourcesTitle={AUDIT_EVIDENCE_CONTROL_LINEAGE_FOLLOW_UPS_TITLE}
      sourcesIntro={AUDIT_EVIDENCE_CONTROL_LINEAGE_SOURCES_INTRO}
      sources={auditEvidenceSourcesForProductLine(productLine)}
      sourcesHeadingId="audit-evidence-control-lineage-where-to-go-next"
      readingBodyClassName={HELP_PAGE_LAYOUT.readingBody}
      hubSecondary
    />
  );
}