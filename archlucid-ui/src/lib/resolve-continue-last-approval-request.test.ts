import { describe, expect, it } from "vitest";

import {
  APPROVAL_QUEUE_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastApprovalRequest,
} from "@/lib/resolve-continue-last-approval-request";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

function request(overrides: Partial<GovernanceApprovalRequest> = {}): GovernanceApprovalRequest {
  return {
    approvalRequestId: "req-1",
    runId: "run-1",
    manifestVersion: "v1",
    sourceEnvironment: "dev",
    targetEnvironment: "prod",
    status: "Submitted",
    requestedBy: "Ada",
    reviewedBy: null,
    requestComment: null,
    reviewComment: null,
    requestedUtc: "2026-01-01T00:00:00Z",
    reviewedUtc: null,
    ...overrides,
  };
}

describe("resolveContinueLastApprovalRequest", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastApprovalRequest(null)).toBeNull();
    expect(resolveContinueLastApprovalRequest({})).toBeNull();
    expect(resolveContinueLastApprovalRequest("nope")).toBeNull();
    expect(resolveContinueLastApprovalRequest([])).toBeNull();
  });

  it("falls back to the most recently requested approval when no recent view exists", () => {
    const match = resolveContinueLastApprovalRequest([
      request({ approvalRequestId: "req-old", requestedUtc: "2025-01-01T00:00:00Z", manifestVersion: "old" }),
      request({ approvalRequestId: "req-new", requestedUtc: "2026-06-01T00:00:00Z", manifestVersion: "new" }),
    ]);

    expect(match?.approvalRequestId).toBe("req-new");
  });

  it("resumes the saved approval request before fallback and reranks when it disappears", () => {
    const key = APPROVAL_QUEUE_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, "remembered");

    try {
      const remembered = request({ approvalRequestId: "remembered", requestedUtc: "2026-08-01T00:00:00Z" });
      const fallback = request({ approvalRequestId: "fallback", requestedUtc: "2026-08-20T00:00:00Z" });

      expect(resolveContinueLastApprovalRequest([fallback, remembered])?.approvalRequestId).toBe("remembered");
      expect(resolveContinueLastApprovalRequest([fallback])?.approvalRequestId).toBe("fallback");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
