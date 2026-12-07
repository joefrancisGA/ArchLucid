import type { RunDetail } from "@/types/authority";

import { fixtureManifestSummary } from "./manifest-summary";
import { fixtureRunDetail } from "./run-detail";
import { FIXTURE_MANIFEST_ID } from "./ids";

/** Sealed GUID run for FND-110 Activity correction export deep link mock E2E. */
export const FND110_ASSESSMENT_CORRECTION_RUN_ID = "f0011000-0000-4000-8000-000000000010" as const;

export const FND110_DESCRIPTOR_SHA256 =
  "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb" as const;

export function fixtureFnd110AssessmentCorrectionRunDetail(): RunDetail {
  const base = fixtureRunDetail();

  return {
    ...base,
    run: {
      ...base.run,
      runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
      goldenManifestId: FIXTURE_MANIFEST_ID,
    },
  };
}

export function fixtureFnd110AssessmentCorrectionManifestSummary() {
  return {
    ...fixtureManifestSummary(),
    runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
    manifestHash: FND110_DESCRIPTOR_SHA256,
  };
}

export function fixtureFnd110AssessmentCorrectionStatusView() {
  return {
    originalAssessmentId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
    originalDescriptorSha256: FND110_DESCRIPTOR_SHA256,
    displayState: "originalSealed",
    investigationState: "originalSealed",
    coverageComplete: true,
    supersessions: [],
  };
}