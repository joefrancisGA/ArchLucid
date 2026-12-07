import type { EvidenceContradictionReview } from "./evidence-contradiction-review";
import type { ChecklistCoverageItem } from "./findings-snapshot-insight-density";

export type ScopedEvidenceContradictionChecklistRow = {
  readonly findingId: string;
  readonly review: EvidenceContradictionReview;
};

/** Checklist rows that carry a validated FND-115 review projection. */
export function selectScopedEvidenceContradictionReviews(
  items: readonly ChecklistCoverageItem[],
): readonly EvidenceContradictionReview[] {
  return selectScopedEvidenceContradictionChecklistRows(items).map((row) => row.review);
}

/** Finding-bound rows for case-link mounts on infra and path-inspect surfaces. */
export function selectScopedEvidenceContradictionChecklistRows(
  items: readonly ChecklistCoverageItem[],
): readonly ScopedEvidenceContradictionChecklistRow[] {
  const rows: ScopedEvidenceContradictionChecklistRow[] = [];

  for (const item of items) {
    if (item.contradiction !== undefined) {
      rows.push({ findingId: item.findingId, review: item.contradiction });
    }
  }

  return rows;
}