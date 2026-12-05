import type { EvidenceContradictionReview } from "./evidence-contradiction-review";
import type { ChecklistCoverageItem } from "./findings-snapshot-insight-density";

/** Checklist rows that carry a validated FND-115 review projection. */
export function selectScopedEvidenceContradictionReviews(
  items: readonly ChecklistCoverageItem[],
): readonly EvidenceContradictionReview[] {
  const reviews: EvidenceContradictionReview[] = [];

  for (const item of items) {
    if (item.contradiction !== undefined) {
      reviews.push(item.contradiction);
    }
  }

  return reviews;
}