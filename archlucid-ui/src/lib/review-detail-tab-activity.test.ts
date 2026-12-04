import { describe, expect, it } from "vitest";

import { deriveReviewDetailTabActivityAt } from "@/lib/review-detail-tab-activity";

const manifestWithoutCreatedTime = {
  createdUtc: "",
  manifestId: "manifest-1",
  runId: "run-1",
  manifestHash: "fixture-hash",
  ruleSetId: "fixture-rule-set",
  ruleSetVersion: "1",
  decisionCount: 0,
  warningCount: 0,
  unresolvedIssueCount: 0,
  status: "Completed",
};

describe("review-detail-tab-activity (P-01–P-03)", () => {
  it("does not show review-package activity without a stored manifest ID", () => {
    const activity = deriveReviewDetailTabActivityAt({
      run: {
        runId: "run-1",
        projectId: "proj-1",
        structuralExecutionMode: "Real",
        createdUtc: "2026-08-01T00:00:00.000Z",
        completedUtc: "2026-08-08T00:00:00.000Z",
      },
      manifestSummary: null,
      manifestId: "   ",
      findings: [],
      operatorGovernanceDecisionUtc: null,
    });

    expect(activity.overview).toBe("2026-08-08T00:00:00.000Z");
    expect(activity["review-package"]).toBeNull();
  });

  it("falls back review-package activity to completedUtc when manifest created time is missing", () => {
    const activity = deriveReviewDetailTabActivityAt({
      run: {
        runId: "run-1",
        projectId: "proj-1",
        structuralExecutionMode: "Real",
        createdUtc: "2026-08-01T00:00:00.000Z",
        completedUtc: "2026-08-08T00:00:00.000Z",
      },
      manifestSummary: manifestWithoutCreatedTime,
      manifestId: "manifest-1",
      findings: [],
      operatorGovernanceDecisionUtc: null,
    });

    expect(activity["review-package"]).toBe("2026-08-08T00:00:00.000Z");
    expect(activity.architecture).toBe("2026-08-08T00:00:00.000Z");
    expect(activity.architecture).not.toBe("2026-08-01T00:00:00.000Z");
  });

  it("falls back review-package activity when manifest created time is missing (P-05)", () => {
    const activity = deriveReviewDetailTabActivityAt({
      run: {
        runId: "run-1",
        projectId: "proj-1",
        structuralExecutionMode: "Real",
        createdUtc: "2026-08-01T00:00:00.000Z",
        completedUtc: "2026-08-08T00:00:00.000Z",
      },
      manifestSummary: manifestWithoutCreatedTime,
      manifestId: "manifest-1",
      findings: [],
      operatorGovernanceDecisionUtc: null,
    });

    expect(activity["review-package"]).toBe("2026-08-08T00:00:00.000Z");
  });
});
