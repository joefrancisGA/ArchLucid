import { describe, expect, it } from "vitest";

import { governanceLineageApprovalDisplayTitle } from "@/app/(operator)/governance/approval-requests/[id]/lineage/_sections/governance-lineage-approval-display-title";
import { resolveNextApprovalRequest } from "@/lib/resolve-next-approval-request";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

function request(overrides: Partial<GovernanceApprovalRequest> = {}): GovernanceApprovalRequest {
  return {
    approvalRequestId: "apr-1",
    runId: "run-1",
    manifestVersion: "v1",
    sourceEnvironment: "dev",
    targetEnvironment: "prod",
    status: "Pending",
    requestedBy: "alex@contoso.com",
    reviewedBy: null,
    requestComment: "Promote claims",
    reviewComment: null,
    requestedUtc: "2026-08-01T00:00:00.000Z",
    reviewedUtc: null,
    ...overrides,
  };
}

describe("resolveNextApprovalRequest", () => {
  it("returns the next older request in queue order", () => {
    const next = resolveNextApprovalRequest(
      [
        request({
          approvalRequestId: "newer",
          requestComment: "Newer",
          requestedUtc: "2026-08-20T00:00:00.000Z",
        }),
        request({
          approvalRequestId: "older",
          requestComment: "Older",
          requestedUtc: "2026-08-01T00:00:00.000Z",
        }),
      ],
      "newer",
    );

    expect(next?.approvalRequestId).toBe("older");
    expect(next?.href).toBe("/governance/approval-requests/older/lineage");
    expect(next?.title).toBe("Older");
  });

  it("uses the same whole-grapheme preview in lineage and next-approval navigation", () => {
    const prefix = "x".repeat(76);
    const requestComment = prefix + "👩‍💻" + " extends the approval title";
    const approvals = [
      request({ approvalRequestId: "newer", requestedUtc: "2026-08-20T00:00:00Z" }),
      request({ approvalRequestId: "older", requestComment }),
    ];

    expect(governanceLineageApprovalDisplayTitle(requestComment)).toBe(prefix + "…");
    expect(resolveNextApprovalRequest(approvals, "newer")?.title).toBe(prefix + "…");
  });

  it("opens the next older request when timestamps use different offsets", () => {
    const requests = [
      request({ approvalRequestId: "older", requestedUtc: "2026-08-20T12:30:00+02:00" }),
      request({ approvalRequestId: "unknown-date", requestedUtc: "unreadable" }),
      request({ approvalRequestId: "newer", requestedUtc: "2026-08-20T11:00:00Z" }),
    ];

    expect(resolveNextApprovalRequest(requests, "newer")?.approvalRequestId).toBe("older");
    expect(resolveNextApprovalRequest(requests, "older")?.approvalRequestId).toBe("unknown-date");
  });
});
