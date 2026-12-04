import { describe, expect, it } from "vitest";
import { REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/findings/review-uncited-band-empty-not-load-failure-copy";
import { GOVERNANCE_FINDINGS_HIDE_GENERIC_FILTER_EMPTY_LINE } from "@/lib/governance/governance-findings-hide-generic-filter-empty-copy";
import { REVIEW_LIFECYCLE_TAB_HASH_RESTORED_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/review-lifecycle-tab-hash-restored-not-load-failure-copy";
import { REVIEW_FINDINGS_LAST_VISIT_RESTORE_NOT_LOAD_FAILURE_LINE } from "@/lib/findings/review-findings-last-visit-restore-not-load-failure-copy";

describe("score-lift round101 batch honesty", () => {
  it("keeps the uncited-band empty state scoped to the current filters", () => {
    expect(REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE).toContain("No uncited findings match the current filters");
    expect(REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE).toContain("not a failed findings read");
    expect(REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE).not.toContain("package has zero uncited findings");
  });

  it("hide generic, lifecycle hash, last-visit restore", () => {
    expect(GOVERNANCE_FINDINGS_HIDE_GENERIC_FILTER_EMPTY_LINE).toContain("filter-empty");
    expect(REVIEW_LIFECYCLE_TAB_HASH_RESTORED_NOT_LOAD_FAILURE_LINE).toContain("hash anchor");
    expect(REVIEW_FINDINGS_LAST_VISIT_RESTORE_NOT_LOAD_FAILURE_LINE).toContain("last visit");
  });
});
