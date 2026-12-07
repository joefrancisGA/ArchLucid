import { describe, expect, it } from "vitest";

import { normalizeAssessmentCorrectionDescriptorSha256 } from "@/lib/historical-revalidation/normalize-assessment-correction-descriptor";
import { FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW } from "@/lib/historical-revalidation/fnd110-api-wire-view-fixture";

import { resolveRunDetailAssessmentCorrectionPin } from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

describe("manifest detail HTTP wire contract (FND-110)", () => {
  it("maps Api assessment correction view onto manifest detail pin + descriptor", () => {
    const manifestHash = "a".repeat(64);
    const pin = resolveRunDetailAssessmentCorrectionPin({
      routeRunId: FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.originalAssessmentId,
      manifestHashForUi: manifestHash,
    });

    expect(pin.assessmentId).toBe(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.originalAssessmentId);
    expect(pin.descriptorSha256).toBe(normalizeAssessmentCorrectionDescriptorSha256(manifestHash));
    expect(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.state).toBe("originalSealed");
    expect(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.authoritativeAssessmentId).toBeNull();
    expect(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.history).toEqual([]);
  });
});