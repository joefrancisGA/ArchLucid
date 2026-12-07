import { describe, expect, it } from "vitest";

import { FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW } from "@/lib/historical-revalidation/fnd110-api-wire-view-fixture";
import { normalizeAssessmentCorrectionDescriptorSha256 } from "@/lib/historical-revalidation/normalize-assessment-correction-descriptor";
import { resolveRunDetailAssessmentCorrectionPin } from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

describe("SignedRecordsListClient FND-110 HTTP wire contract", () => {
  it("maps Api view originalAssessmentId onto scoped list pin when seal digest matches descriptor", () => {
    const sealDigest = "c".repeat(64);
    const pin = resolveRunDetailAssessmentCorrectionPin({
      routeRunId: FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.originalAssessmentId,
      manifestHashForUi: sealDigest,
    });

    expect(pin.assessmentId).toBe(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.originalAssessmentId);
    expect(pin.descriptorSha256).toBe(normalizeAssessmentCorrectionDescriptorSha256(sealDigest));
    expect(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.state).toBe("originalSealed");
  });
});