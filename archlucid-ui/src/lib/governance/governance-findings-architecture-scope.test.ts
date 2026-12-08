import { describe, expect, it } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import {
  buildGovernanceFindingsArchitectureRunIdSet,
  deriveGovernanceFindingsArchitectureScopeHonesty,
  governanceFindingsArchitectureScopeHrefFromSearch,
  matchesGovernanceFindingsArchitectureScope,
  resolveGovernanceFindingsArchitectureScopeFromUrl,
  scopedArchitectureIdFromQuery,
} from "@/lib/governance/governance-findings-architecture-scope";
import { GOVERNANCE_FINDINGS_RESOURCE_GROUP_KEY_PARAM } from "@/lib/governance/governance-findings-resource-group-disclosure-url";

const architectureId = "architecture-identity-001";

function row(runId: string): GovernanceFindingQueueRow {
  return {
    runId,
    runLabel: runId,
    manifestId: "manifest-1",
    findingId: `finding-${runId}`,
    title: "Sample finding",
    severity: "High",
    category: "Security",
    status: "Open",
    recommended: "Fix",
    recordKind: "finding",
  };
}

describe("governance-findings-architecture-scope (AO-28)", () => {
  it("AO-28: default query includes architecture id when last-open set", () => {
    const resolved = resolveGovernanceFindingsArchitectureScopeFromUrl(null, architectureId);

    expect(resolved.architectureId).toBe(architectureId);
    expect(resolved.explicit).toBe(false);
    expect(
      governanceFindingsArchitectureScopeHrefFromSearch("", architectureId, "/governance/findings"),
    ).toBe("/governance/findings?architectureId=architecture-identity-001");
  });

  it("clears stale resource-group disclosure when architecture scope changes", () => {
    const href = governanceFindingsArchitectureScopeHrefFromSearch(
      `groupBy=resource&${GOVERNANCE_FINDINGS_RESOURCE_GROUP_KEY_PARAM}=resource%3Aabc`,
      architectureId,
      "/governance/findings",
    );

    expect(href).toBe(
      "/governance/findings?groupBy=resource&architectureId=architecture-identity-001",
    );
    expect(href).not.toContain(GOVERNANCE_FINDINGS_RESOURCE_GROUP_KEY_PARAM);
  });


  it("treats whitespace-only architecture id as all-architectures scope without dropping filters", () => {
    const href = governanceFindingsArchitectureScopeHrefFromSearch(
      "filter=open",
      "   ",
      "/governance/findings",
    );

    expect(href).toBe("/governance/findings?filter=open&architectureId=all");
  });
  it("treats architectureId=all as explicit all-architectures scope", () => {
    expect(scopedArchitectureIdFromQuery("all")).toBeNull();
    expect(
      resolveGovernanceFindingsArchitectureScopeFromUrl("all", architectureId),
    ).toEqual({ architectureId: null, explicit: true });
  });

  it("matches draft registry parents when architecture id casing differs from the URL scope", () => {
    const upperArchitectureId = architectureId.toUpperCase();
    const runIds = buildGovernanceFindingsArchitectureRunIdSet({
      architectureId,
      architectureReviews: [],
      draftRegistryEntries: [
        {
          draftId: "draft-1",
          displayName: "Draft",
          customerStatus: "Drafting",
          ownerLabel: "You",
          lastUpdatedUtc: "2026-01-01T00:00:00Z",
          linkedReviewId: "run-b",
          serverUpdatedUtc: "2026-01-01T00:00:00Z",
          parentArchitectureId: upperArchitectureId,
        },
      ],
    });

    expect(matchesGovernanceFindingsArchitectureScope(row("run-b"), runIds)).toBe(true);
  });

  it("filters rows to architecture-linked review run ids", () => {
    const runIds = buildGovernanceFindingsArchitectureRunIdSet({
      architectureId,
      architectureReviews: [{ runId: "run-a", createdUtc: "2026-01-01T00:00:00Z" }],
      draftRegistryEntries: [
        {
          draftId: "draft-1",
          displayName: "Draft",
          customerStatus: "Drafting",
          ownerLabel: "You",
          lastUpdatedUtc: "2026-01-01T00:00:00Z",
          linkedReviewId: "run-b",
          serverUpdatedUtc: "2026-01-01T00:00:00Z",
          parentArchitectureId: architectureId,
        },
      ],
    });

    expect(matchesGovernanceFindingsArchitectureScope(row("run-a"), runIds)).toBe(true);
    expect(matchesGovernanceFindingsArchitectureScope(row("run-b"), runIds)).toBe(true);
    expect(matchesGovernanceFindingsArchitectureScope(row("run-other"), runIds)).toBe(false);
  });

  it("matches every row when architecture scope is unset (null run-id set)", () => {
    expect(matchesGovernanceFindingsArchitectureScope(row("run-a"), null)).toBe(true);
    expect(matchesGovernanceFindingsArchitectureScope(row("run-other"), null)).toBe(true);
  });

  it("matches no rows when the scoped run-id set is empty", () => {
    const emptyRunIds = buildGovernanceFindingsArchitectureRunIdSet({
      architectureId,
      architectureReviews: [],
      draftRegistryEntries: [],
    });

    expect(emptyRunIds.size).toBe(0);
    expect(matchesGovernanceFindingsArchitectureScope(row("run-a"), emptyRunIds)).toBe(false);
  });

  it("reports hidden other-architecture findings with CA-40-style honesty", () => {
    const allRows = [row("run-a"), row("run-other")];
    const architectureScopedRows = [row("run-a"), { ...row("run-a"), recordKind: "decision" as const }];

    const honesty = deriveGovernanceFindingsArchitectureScopeHonesty(allRows, architectureScopedRows, true);

    expect(honesty.hiddenCount).toBe(1);
    expect(honesty.line).toBe("1 finding from other architectures hidden");
  });
});
