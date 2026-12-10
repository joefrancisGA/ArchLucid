import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  isGovernanceLineageIncomplete,
  resolveGovernanceApprovalLineage,
} from "@/lib/governance/governance-lineage-demo-fallback";
import type { GovernanceLineageResult } from "@/types/governance-dashboard";

function emptyLineage(): GovernanceLineageResult {
  return {
    approvalRequest: {
      approvalRequestId: "claims-intake-approval-001",
      runId: "customer-intake-modernization-run",
      manifestVersion: "",
      sourceEnvironment: "",
      targetEnvironment: "",
      status: "",
      requestedBy: "",
      requestedUtc: "",
    },
    topFindings: [],
    promotions: [],
  };
}

describe("governance-lineage-demo-fallback", () => {
  beforeEach(() => {
    vi.stubEnv("NEXT_PUBLIC_DEMO_MODE", "true");
  });

  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it("detects incomplete lineage payloads", () => {
    expect(isGovernanceLineageIncomplete(emptyLineage())).toBe(true);
  });

  it("keeps complete API lineage instead of showcase fallback", () => {
    const complete: GovernanceLineageResult = {
      ...emptyLineage(),
      approvalRequest: {
        ...emptyLineage().approvalRequest,
        manifestVersion: "1.0.0",
        sourceEnvironment: "dev",
        targetEnvironment: "test",
        status: "Approved",
        requestedBy: "Alex Kim",
        requestedUtc: "2026-01-14T20:00:00.000Z",
      },
      topFindings: [
        {
          findingId: "finding-1",
          title: "Sample",
          engineType: "Policy",
          severity: "High",
          traceCompletenessRatio: 0.9,
        },
      ],
      promotions: [
        {
          promotionRecordId: "promo-1",
          runId: "run-1",
          manifestVersion: "1.0.0",
          sourceEnvironment: "dev",
          targetEnvironment: "test",
          promotedBy: "Taylor Morgan",
          approvalRequestId: "claims-intake-approval-001",
          notes: null,
          promotedUtc: "2026-01-14T22:06:00.000Z",
        },
      ],
    };

    expect(resolveGovernanceApprovalLineage("claims-intake-approval-001", complete)).toEqual(complete);
  });

  it("returns curated fallback when API lineage is incomplete for showcase approval id", () => {
    const resolved = resolveGovernanceApprovalLineage("claims-intake-approval-001", emptyLineage());

    expect(resolved).not.toBeNull();
    expect(resolved?.approvalRequest.status).toBe("Approved");
    expect(resolved?.topFindings.length).toBeGreaterThan(0);
    expect(resolved?.promotions.length).toBeGreaterThan(0);
  });
});
