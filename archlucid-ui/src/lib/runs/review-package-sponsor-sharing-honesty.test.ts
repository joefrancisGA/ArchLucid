import { describe, expect, it } from "vitest";

import {
  REVIEW_PACKAGE_SHARING_PROOF_UNAVAILABLE_COPY,
  resolveReviewPackageSharingLine,
} from "./review-package-sponsor-sharing-honesty";

describe("review-package-sponsor-sharing-honesty", () => {
  it("keeps explicit commit block reasons", () => {
    expect(
      resolveReviewPackageSharingLine({
        commitBlockedReason: "Evidence is incomplete.",
        proofGateLoadState: "unavailable",
      }),
    ).toBe("Evidence is incomplete.");
  });

  it("withholds the all-clear sharing line while proof gate is unavailable", () => {
    expect(
      resolveReviewPackageSharingLine({
        commitBlockedReason: null,
        proofGateLoadState: "unavailable",
      }),
    ).toBe(REVIEW_PACKAGE_SHARING_PROOF_UNAVAILABLE_COPY);
  });

  it("restores the all-clear line after proof gate loads", () => {
    expect(
      resolveReviewPackageSharingLine({
        commitBlockedReason: null,
        proofGateLoadState: "loaded",
      }),
    ).toBe("Nothing on this package blocks sharing.");
  });
});