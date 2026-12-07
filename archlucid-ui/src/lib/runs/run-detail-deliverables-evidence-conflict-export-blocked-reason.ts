import {
  hasUnresolvedEvidenceConflict,
  type AnalysisCoverage,
} from "@/lib/analysis-coverage";

export const RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE =
  "Export blocked: unresolved evidence conflict must be adjudicated before deliverables export." as const;

/** FND-116 mounted export negative control — sealed deliverables stay blocked while authority conflict remains. */
export function runDetailDeliverablesEvidenceConflictExportBlockedReason(
  analysisCoverage: AnalysisCoverage | null | undefined,
): string | null {
  if (!hasUnresolvedEvidenceConflict(analysisCoverage)) {
    return null;
  }

  return RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE;
}