import { describe, expect, it } from "vitest";

import { parseAssessmentCorrectionStatusView } from "./parse-assessment-correction-status";

describe("parseAssessmentCorrectionStatusView", () => {
  it("accepts camelCase API payloads", () => {
    const parsed = parseAssessmentCorrectionStatusView({
      originalAssessmentId: "11111111-1111-1111-1111-111111111111",
      authoritativeAssessmentId: "22222222-2222-2222-2222-222222222222",
      state: "investigationPending",
      history: [
        {
          supersessionId: "33333333-3333-3333-3333-333333333333",
          originalAssessmentId: "11111111-1111-1111-1111-111111111111",
          correctedAssessmentId: "22222222-2222-2222-2222-222222222222",
          originalDescriptorSha256: "a".repeat(64),
          correctedOutputSha256: "b".repeat(64),
          actorPrincipalId: "reviewer@example.com",
          investigationState: "investigationPending",
          recordedAtUtc: "2026-12-05T00:00:00Z",
          campaignId: null,
          supersessionApprovalId: null,
        },
      ],
    });

    expect(parsed?.state).toBe("investigationPending");
    expect(parsed?.history).toHaveLength(1);
    expect(parsed?.history[0]?.investigationState).toBe("investigationPending");
  });

  it("normalizes PascalCase enum wire values", () => {
    const parsed = parseAssessmentCorrectionStatusView({
      OriginalAssessmentId: "11111111-1111-1111-1111-111111111111",
      State: "AuthoritativeCorrected",
      History: [],
    });

    expect(parsed?.state).toBe("authoritativeCorrected");
  });
});