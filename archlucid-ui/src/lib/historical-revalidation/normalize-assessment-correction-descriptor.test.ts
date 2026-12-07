import { describe, expect, it } from "vitest";

import { normalizeAssessmentCorrectionDescriptorSha256 } from "./normalize-assessment-correction-descriptor";

const DIGEST = "a".repeat(64);

describe("normalizeAssessmentCorrectionDescriptorSha256", () => {
  it("accepts bare lowercase hex and sha256-prefixed values", () => {
    expect(normalizeAssessmentCorrectionDescriptorSha256(DIGEST)).toBe(DIGEST);
    expect(normalizeAssessmentCorrectionDescriptorSha256(`sha256:${DIGEST}`)).toBe(DIGEST);
    expect(normalizeAssessmentCorrectionDescriptorSha256(` SHA256:${DIGEST.toUpperCase()} `)).toBe(DIGEST);
  });

  it("rejects non-digest manifest hash shapes", () => {
    expect(normalizeAssessmentCorrectionDescriptorSha256("sha256-demo")).toBeNull();
    expect(normalizeAssessmentCorrectionDescriptorSha256("")).toBeNull();
    expect(normalizeAssessmentCorrectionDescriptorSha256(null)).toBeNull();
  });
});