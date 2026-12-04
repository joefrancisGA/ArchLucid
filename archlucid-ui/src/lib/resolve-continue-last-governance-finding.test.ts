import { describe, expect, it, beforeEach } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { OPERATOR_RECENT_VIEWS_STORAGE_KEY } from "@/lib/operator/operator-recent-views";
import { resolveContinueLastGovernanceFinding } from "@/lib/resolve-continue-last-governance-finding";

function row(overrides: Partial<GovernanceFindingQueueRow> = {}): GovernanceFindingQueueRow {
  return {
    runId: "run-1",
    runLabel: "Review 1",
    manifestId: "manifest-1",
    findingId: "finding-1",
    title: "Private endpoint gap",
    severity: "High",
    category: "Security",
    status: "Open",
    recommended: "Fix",
    recordKind: "finding",
    agingDays: 2,
    ...overrides,
  };
}

describe("resolveContinueLastGovernanceFinding", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("returns null when input is not an array", () => {
    expect(resolveContinueLastGovernanceFinding(null)).toBeNull();
    expect(resolveContinueLastGovernanceFinding({})).toBeNull();
    expect(resolveContinueLastGovernanceFinding("nope")).toBeNull();
    expect(resolveContinueLastGovernanceFinding([])).toBeNull();
  });

  it("preserves findings queue runId on continue-last href when scoped", () => {
    const match = resolveContinueLastGovernanceFinding(
      [row({ findingId: "finding-old", title: "Oldest", agingDays: 12 })],
      "run-queue-scope",
    );

    expect(match?.href).toBe("/architecture/reviews/run-1/findings/finding-old?runId=run-queue-scope");
  });

  it("ignores rows without a stored run id", () => {
    const match = resolveContinueLastGovernanceFinding([row({ runId: "", agingDays: 99 }), row({ findingId: "valid", agingDays: 1 })]);
    expect(match?.findingId).toBe("valid");
  });

  it("falls back to the oldest open finding when no recent view exists", () => {
    const match = resolveContinueLastGovernanceFinding([
      row({ findingId: "finding-new", title: "Newer", agingDays: 1 }),
      row({ findingId: "finding-old", title: "Oldest", agingDays: 12 }),
    ]);

    expect(match?.findingId).toBe("finding-old");
    expect(match?.href).toBe("/architecture/reviews/run-1/findings/finding-old");
  });

  it("uses nested focusedFinding when inhabited inspect options are wired", () => {
    const match = resolveContinueLastGovernanceFinding(
      [row({ findingId: "finding-old", title: "Oldest", agingDays: 12 })],
      null,
      { architectureId: "arch-1", isWorkingMode: true },
    );

    expect(match?.href).toBe(
      "/architecture/architectures/arch-1/findings?runId=run-1&focusedFinding=finding-old",
    );
  });

  it("does not resume a different review just because its finding ID matches", () => {
    localStorage.setItem(OPERATOR_RECENT_VIEWS_STORAGE_KEY, JSON.stringify({
      schemaVersion: 2,
      entries: [{
        href: "/architecture/reviews/architecture-run/findings/reused-key/evidence-trace",
        label: "Previously viewed architecture finding",
        kind: "finding",
        visitedAtUtc: "2026-12-03T00:00:00.000Z",
      }],
    }));
    const match = resolveContinueLastGovernanceFinding([
      row({ runId: "securenow-run", findingId: "reused-key", title: "Different finding with the same key", agingDays: 1 }),
      row({ runId: "securenow-run", findingId: "older-open", title: "Oldest in current review", agingDays: 7 }),
    ], "securenow-run");
    expect(match?.title).toBe("Oldest in current review");
    expect(match?.href).toBe("/architecture/reviews/securenow-run/findings/older-open?runId=securenow-run");
    expect(resolveContinueLastGovernanceFinding([], "securenow-run", undefined,
      { allowRecentWithoutLoadedRow: true })).toBeNull();
  });

  it("matches recent view when queue row findingId retains padding", () => {
    localStorage.setItem(
      OPERATOR_RECENT_VIEWS_STORAGE_KEY,
      JSON.stringify({
        schemaVersion: 2,
        entries: [
          {
            href: "/architecture/reviews/run-1/findings/finding-recent",
            label: "Recent",
            kind: "finding",
            visitedAtUtc: "2026-10-01T00:00:00.000Z",
          },
        ],
      }),
    );

    const match = resolveContinueLastGovernanceFinding([
      row({ findingId: "finding-other", title: "Other", agingDays: 50 }),
      row({ findingId: "  finding-recent  ", title: "Recent row", agingDays: 1 }),
    ]);

    expect(match?.title).toBe("Recent row");
    expect(match?.findingId).toBe("  finding-recent  ");
  });
});
