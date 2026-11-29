import { describe, expect, it } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { resolveGovernanceAssignedToMeOldestFinding } from "@/lib/governance/resolve-governance-assigned-to-me-oldest-finding";

const baseRow = (overrides: Partial<GovernanceFindingQueueRow>): GovernanceFindingQueueRow => ({
  runId: "run-1",
  runLabel: "Review A",
  manifestId: "manifest-1",
  findingId: "finding-1",
  title: "Alpha",
  severity: "Medium",
  category: "Security",
  status: "Open",
  recordKind: "finding",
  recommended: "Fix",
  policyRuleId: null,
  ownerUserId: "owner@contoso.com",
  waiverExpiresAtUtc: null,
  lastReviewedUtc: null,
  revisitDueUtc: null,
  agingDays: 1,
  isStale: false,
  ...overrides,
});

describe("resolveGovernanceAssignedToMeOldestFinding", () => {
  it("returns the finding with the highest aging days", () => {
    const target = resolveGovernanceAssignedToMeOldestFinding([
      baseRow({ findingId: "newer", agingDays: 2 }),
      baseRow({ findingId: "oldest", agingDays: 14, title: "Stale boundary gap" }),
      baseRow({ findingId: "middle", agingDays: 7 }),
    ]);

    expect(target).toEqual({
      findingId: "oldest",
      findingTitle: "Stale boundary gap",
      runId: "run-1",
      agingDays: 14,
    });
  });

  it("uses the displayed exception expiry to break an aging tie", () => {
    const target = resolveGovernanceAssignedToMeOldestFinding([
      baseRow({ findingId: "later", revisitDueUtc: "2026-09-02T00:00:00Z" }),
      baseRow({ findingId: "sooner", revisitDueUtc: "", waiverExpiresAtUtc: "2026-09-01T00:00:00Z" }),
    ]);

    expect(target?.findingId).toBe("sooner");
  });

  it("ignores architecture decision rows", () => {
    const target = resolveGovernanceAssignedToMeOldestFinding([
      baseRow({ findingId: "decision-1", recordKind: "decision", agingDays: 99 }),
      baseRow({ findingId: "finding-1", agingDays: 3 }),
    ]);

    expect(target?.findingId).toBe("finding-1");
  });

  it("uses soonest due date when aging days are not stored on a row", () => {
    const target = resolveGovernanceAssignedToMeOldestFinding([
      baseRow({ findingId: "zero-aging", agingDays: 0, revisitDueUtc: "2026-12-01T00:00:00Z" }),
      baseRow({ findingId: "no-aging-sooner-due", agingDays: undefined, revisitDueUtc: "2026-01-01T00:00:00Z" }),
    ]);

    expect(target?.findingId).toBe("no-aging-sooner-due");
  });

  it("uses one due-date order for mixed aging data regardless of input order", () => {
    const older = baseRow({ findingId: "older", agingDays: 14, revisitDueUtc: "2026-12-03T00:00:00Z" });
    const newer = baseRow({ findingId: "newer", agingDays: 2, revisitDueUtc: "2026-12-01T00:00:00Z" });
    const noAge = baseRow({ findingId: "unknown", agingDays: undefined, revisitDueUtc: "2026-12-02T00:00:00Z" });

    for (const rows of [
      [older, newer, noAge], [older, noAge, newer],
      [newer, older, noAge], [newer, noAge, older],
      [noAge, older, newer], [noAge, newer, older],
    ]) {
      expect(resolveGovernanceAssignedToMeOldestFinding(rows)?.findingId).toBe("newer");
    }
  });

  it("does not let a decision without aging disable findings-only aging order", () => {
    const target = resolveGovernanceAssignedToMeOldestFinding([
      baseRow({ findingId: "decision", recordKind: "decision", agingDays: undefined }),
      baseRow({ findingId: "older", agingDays: 14, revisitDueUtc: "2026-12-03T00:00:00Z" }),
      baseRow({ findingId: "newer", agingDays: 2, revisitDueUtc: "2026-12-01T00:00:00Z" }),
    ]);
    expect(target?.findingId).toBe("older");
  });
});
