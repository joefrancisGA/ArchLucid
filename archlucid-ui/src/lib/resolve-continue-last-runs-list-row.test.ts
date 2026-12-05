import { describe, expect, it } from "vitest";

import { OPERATOR_RECENT_VIEWS_STORAGE_KEY } from "@/lib/operator/operator-recent-views";

import { resolveContinueLastRunsListRow } from "@/lib/resolve-continue-last-runs-list-row";
import type { RunSummary } from "@/types/authority";

function run(overrides: Partial<RunSummary> = {}): RunSummary {
  return {
    runId: "run-1",
    projectId: "project-1",
    title: "Platform review",
    createdUtc: "2026-01-01T00:00:00Z",
    status: "Committed",
    hasGoldenManifest: true,
    ...overrides,
  } as RunSummary;
}

describe("resolveContinueLastRunsListRow", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastRunsListRow(null)).toBeNull();
    expect(resolveContinueLastRunsListRow({})).toBeNull();
    expect(resolveContinueLastRunsListRow("nope")).toBeNull();
    expect(resolveContinueLastRunsListRow([])).toBeNull();
  });

  it("prefers the most recently created run when no recent view exists", () => {
    const match = resolveContinueLastRunsListRow([
      run({ runId: "run-old", createdUtc: "2025-01-01T00:00:00Z" }),
      run({ runId: "run-new", createdUtc: "2026-02-01T00:00:00Z" }),
    ]);

    expect(match?.runId).toBe("run-new");
  });

  it("uses the viewed review before falling back to the latest list row", () => {
    const key = OPERATOR_RECENT_VIEWS_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, JSON.stringify({ schemaVersion: 2, entries: [{
        href: "/architecture/reviews/run-remembered", label: "Saved view", kind: "page", visitedAtUtc: "2026-09-01T00:00:00Z",
      }] }));

    try {
      const remembered = run({ runId: "run-remembered" });
      const fallback = run({ runId: "run-fallback", createdUtc: "2026-08-20T00:00:00Z" });

      expect(resolveContinueLastRunsListRow([fallback, remembered])?.runId).toBe("run-remembered");
      expect(resolveContinueLastRunsListRow([fallback])?.runId).toBe("run-fallback");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
