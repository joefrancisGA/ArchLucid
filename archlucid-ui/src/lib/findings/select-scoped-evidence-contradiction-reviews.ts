import type { ChecklistCoverageItem } from "./findings-snapshot-insight-density";
import type { EvidenceContradictionReview } from "./evidence-contradiction-review";

export type ScopedEvidenceContradictionReviewItem = {
  readonly findingId: string;
  readonly review: EvidenceContradictionReview;
};

export type ScopedEvidenceContradictionChecklistRow = ScopedEvidenceContradictionReviewItem;

/** Checklist rows that carry a validated FND-115 review projection. */
export function selectScopedEvidenceContradictionReviews(
  items: readonly ChecklistCoverageItem[],
): readonly ScopedEvidenceContradictionReviewItem[] {
  const reviews: ScopedEvidenceContradictionReviewItem[] = [];

  for (const item of items) {
    if (item.contradiction !== undefined) {
      reviews.push({ findingId: item.findingId, review: item.contradiction });
    }
  }

  return reviews;
}

/** Alias for infra/path mounts that name checklist rows explicitly. */
export function selectScopedEvidenceContradictionChecklistRows(
  items: readonly ChecklistCoverageItem[],
): readonly ScopedEvidenceContradictionChecklistRow[] {
  return selectScopedEvidenceContradictionReviews(items);
}