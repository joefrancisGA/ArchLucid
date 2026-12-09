import { describe, expect, it } from "vitest";

import {
  conditionalSuppressionDispositionBlockedReason,
  isDispositionAllowedUnderConditionalSuppression,
} from "./conditional-risk-acceptance-disposition-suppression";

describe("conditional-risk-acceptance-disposition-suppression", () => {
  it("blocks deferred dispositions when lifecycle suppresses the finding", () => {
    expect(
      conditionalSuppressionDispositionBlockedReason(true, "Deferred"),
    ).toMatch(/conditional risk acceptance/i);
  });

  it("allows remediated when suppressed", () => {
    expect(isDispositionAllowedUnderConditionalSuppression("Remediated")).toBe(true);
    expect(conditionalSuppressionDispositionBlockedReason(true, "Remediated")).toBeNull();
  });
});