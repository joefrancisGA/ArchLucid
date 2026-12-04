import { describe, expect, it } from "vitest";

import { OPERATOR_RECENT_VIEWS_STORAGE_KEY } from "@/lib/operator/operator-recent-views";

import { resolveContinueLastDecisionRegisterEntry } from "@/lib/resolve-continue-last-decision-register-entry";
import type { ArchitectureDecisionRegisterEntry } from "@/lib/api/governance-stickiness-api";

function decision(overrides: Partial<ArchitectureDecisionRegisterEntry> = {}): ArchitectureDecisionRegisterEntry {
  return {
    decisionId: "decision-1",
    manifestId: "manifest-1",
    runId: "run-1",
    category: "Security",
    title: "Approve private endpoints",
    selectedOption: "Accept",
    rationale: "rationale",
    recordedAtUtc: "2026-01-01T00:00:00Z",
    supportingFindingIds: [],
    ...overrides,
  };
}

describe("resolveContinueLastDecisionRegisterEntry", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastDecisionRegisterEntry(null)).toBeNull();
    expect(resolveContinueLastDecisionRegisterEntry({})).toBeNull();
    expect(resolveContinueLastDecisionRegisterEntry("nope")).toBeNull();
    expect(resolveContinueLastDecisionRegisterEntry([])).toBeNull();
  });

  it("prefers the most recently recorded decision when no recent view exists", () => {
    const match = resolveContinueLastDecisionRegisterEntry([
      decision({ decisionId: "decision-old", recordedAtUtc: "2025-01-01T00:00:00Z" }),
      decision({ decisionId: "decision-new", recordedAtUtc: "2026-02-01T00:00:00Z" }),
    ]);

    expect(match?.decisionId).toBe("decision-new");
  });

  it("orders fallback decisions by instant and ignores unreadable timestamps", () => {
    const latest = decision({ decisionId: "latest", recordedAtUtc: "2026-02-01T10:00:00Z" });
    const earlier = decision({ decisionId: "earlier", recordedAtUtc: "2026-02-01T11:00:00+02:00" });
    const unreadable = decision({ decisionId: "unreadable", recordedAtUtc: "unreadable" });

    expect(resolveContinueLastDecisionRegisterEntry([earlier, latest])).toBe(latest);
    expect(resolveContinueLastDecisionRegisterEntry([unreadable, earlier, latest])).toBe(latest);
    expect(resolveContinueLastDecisionRegisterEntry([unreadable])).toBeNull();
  });

  it("uses a viewed decision manifest before falling back to the latest decision", () => {
    const key = OPERATOR_RECENT_VIEWS_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, JSON.stringify({ schemaVersion: 2, entries: [{
        href: "/governance/sealed-records/manifest-remembered", label: "Saved view", kind: "page", visitedAtUtc: "2026-09-01T00:00:00Z",
      }] }));

    try {
      const remembered = decision({ decisionId: "remembered", manifestId: "manifest-remembered" });
      const fallback = decision({ decisionId: "fallback", recordedAtUtc: "2026-08-20T00:00:00Z" });

      expect(resolveContinueLastDecisionRegisterEntry([fallback, remembered])?.decisionId).toBe("remembered");
      expect(resolveContinueLastDecisionRegisterEntry([fallback])?.decisionId).toBe("fallback");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
