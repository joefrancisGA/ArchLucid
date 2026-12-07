import { describe, expect, it } from "vitest";

import { FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW } from "@/lib/historical-revalidation/fnd110-api-wire-view-fixture";
import { normalizeAssessmentCorrectionDescriptorSha256 } from "@/lib/historical-revalidation/normalize-assessment-correction-descriptor";
import {
  resolveRunDetailAssessmentCorrectionPin,
  sealedAssessmentCorrectionPinReady,
} from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

describe("FND-110 manifest list ↔ detail correction pin coherence", () => {
  it("uses the same assessment id and descriptor rules on list and detail wire shapes", () => {
    const listSealDigest = "c".repeat(64);
    const detailManifestHash = "a".repeat(64);
    const assessmentId = FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.originalAssessmentId;

    const listPin = resolveRunDetailAssessmentCorrectionPin({
      routeRunId: assessmentId,
      manifestHashForUi: listSealDigest,
    });
    const detailPin = resolveRunDetailAssessmentCorrectionPin({
      routeRunId: assessmentId,
      manifestHashForUi: detailManifestHash,
    });

    expect(listPin.assessmentId).toBe(detailPin.assessmentId);
    expect(listPin.assessmentId).toBe(assessmentId);
    expect(listPin.descriptorSha256).toBe(normalizeAssessmentCorrectionDescriptorSha256(listSealDigest));
    expect(detailPin.descriptorSha256).toBe(normalizeAssessmentCorrectionDescriptorSha256(detailManifestHash));
    expect(sealedAssessmentCorrectionPinReady(assessmentId, listPin.descriptorSha256)).toBe(true);
    expect(sealedAssessmentCorrectionPinReady(assessmentId, detailPin.descriptorSha256)).toBe(true);
    expect(FND110_API_WIRE_ASSESSMENT_CORRECTION_VIEW.state).toBe("originalSealed");
  });
});