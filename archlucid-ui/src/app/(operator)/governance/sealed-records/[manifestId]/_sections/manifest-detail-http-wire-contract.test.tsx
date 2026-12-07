import { describe, expect, it } from "vitest";

import { normalizeAssessmentCorrectionDescriptorSha256 } from "@/lib/historical-revalidation/normalize-assessment-correction-descriptor";
import type { AssessmentCorrectionStatusView } from "@/lib/historical-revalidation/assessment-correction-status-types";

import { resolveRunDetailAssessmentCorrectionPin } from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

/** Mirrors Fnd110AssessmentCorrectionPinHttpIntegrationTests camelCase API consumer shape. */
const API_WIRE_VIEW: AssessmentCorrectionStatusView = {
  originalAssessmentId: "f0011000-0000-4000-8000-000000000015",
  authoritativeAssessmentId: null,
  state: "originalSealed",
  history: [],
};

describe("manifest detail HTTP wire contract (FND-110)", () => {
  it("maps Api assessment correction view onto manifest detail pin + descriptor", () => {
    const manifestHash = "a".repeat(64);
    const pin = resolveRunDetailAssessmentCorrectionPin({
      routeRunId: API_WIRE_VIEW.originalAssessmentId,
      manifestHashForUi: manifestHash,
    });

    expect(pin.assessmentId).toBe(API_WIRE_VIEW.originalAssessmentId);
    expect(pin.descriptorSha256).toBe(normalizeAssessmentCorrectionDescriptorSha256(manifestHash));
    expect(API_WIRE_VIEW.state).toBe("originalSealed");
    expect(API_WIRE_VIEW.authoritativeAssessmentId).toBeNull();
    expect(API_WIRE_VIEW.history).toEqual([]);
  });
});