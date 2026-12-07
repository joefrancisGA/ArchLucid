import { describe, expect, it } from "vitest";

import {
  RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM,
  RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID,
  resolveRunDetailAssessmentCorrectionPin,
  runDetailAssessmentCorrectionStatusExportHref,
  runDetailAssessmentCorrectionStatusSectionHref,
  sealedAssessmentCorrectionPinReady,
} from "./assessment-correction-status-run-detail";

const RUN_ID = "11111111-1111-1111-1111-111111111111";
const DESCRIPTOR = "a".repeat(64);

describe("assessment-correction-status-run-detail", () => {
  it("validates sealed assessment pins", () => {
    expect(sealedAssessmentCorrectionPinReady(RUN_ID, DESCRIPTOR)).toBe(true);
    expect(sealedAssessmentCorrectionPinReady("not-a-guid", DESCRIPTOR)).toBe(false);
    expect(sealedAssessmentCorrectionPinReady(RUN_ID, "short")).toBe(false);
  });

  it("builds legacy and tabbed section hrefs", () => {
    expect(runDetailAssessmentCorrectionStatusSectionHref(RUN_ID, { tabbedWorkspace: false })).toBe(
      `#${RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID}`,
    );

    const tabbed = runDetailAssessmentCorrectionStatusSectionHref(RUN_ID, { tabbedWorkspace: true });
    expect(tabbed).toContain("reviewTab=activity");
    expect(tabbed).toContain(`#${RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID}`);
  });

  it("adds export param for tabbed workspace export href", () => {
    const href = runDetailAssessmentCorrectionStatusExportHref(RUN_ID, { tabbedWorkspace: true });
    expect(href).toContain(`${RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM}=1`);
    expect(href).toContain("reviewTab=activity");
  });

  it("binds run-detail pins to route run id and sealed manifest hash (FND-110 3c)", () => {
    expect(
      resolveRunDetailAssessmentCorrectionPin({
        routeRunId: RUN_ID,
        manifestHashForUi: DESCRIPTOR,
      }),
    ).toEqual({ assessmentId: RUN_ID, descriptorSha256: DESCRIPTOR });

    expect(
      resolveRunDetailAssessmentCorrectionPin({
        routeRunId: RUN_ID,
        assessmentId: "  22222222-2222-2222-2222-222222222222  ",
        descriptorSha256: DESCRIPTOR,
        manifestHashFallback: "c".repeat(64),
      }),
    ).toEqual({
      assessmentId: "22222222-2222-2222-2222-222222222222",
      descriptorSha256: DESCRIPTOR,
    });
  });
});