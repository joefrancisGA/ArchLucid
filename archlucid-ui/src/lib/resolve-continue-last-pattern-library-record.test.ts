import { describe, expect, it } from "vitest";

import { OPERATOR_RECENT_VIEWS_STORAGE_KEY } from "@/lib/operator/operator-recent-views";

import { resolveContinueLastPatternLibraryRecord } from "@/lib/resolve-continue-last-pattern-library-record";
import type { PatternLibraryRecord } from "@/lib/pattern-library-types";

function record(patternKey: string): PatternLibraryRecord {
  return {
    patternKey,
    name: `Pattern ${patternKey}`,
    description: "desc",
    domains: ["General"],
    platforms: ["Azure"],
    patternType: "Security",
    adoption: "Emerging",
    risk: "Moderate",
    governance: "Usually approved",
    relatedControls: [],
    relatedPolicyPacks: [],
    reviewCountLabel: "3 reviews",
    tenantCountLabel: "1 tenant",
    overview: "overview",
    whereAppears: "where",
    typicalRisks: [],
    requiredEvidence: [],
    governanceConsiderations: [],
    relatedPolicyRules: [],
    alternatives: [],
    architectureShape: "Reference architecture",
    reviewQuestions: [],
  };
}

describe("resolveContinueLastPatternLibraryRecord", () => {
  it("returns the first record when no recent view exists", () => {
    const match = resolveContinueLastPatternLibraryRecord([
      record("pattern-a"),
      record("pattern-b"),
    ]);

    expect(match?.patternKey).toBe("pattern-a");
  });

  it("uses the recent catalog pattern before falling back to the first listed record", () => {
    const key = OPERATOR_RECENT_VIEWS_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, JSON.stringify({ schemaVersion: 2, entries: [{
        href: "/insights/patterns/remembered", label: "Saved view", kind: "page", visitedAtUtc: "2026-09-01T00:00:00Z",
      }] }));

    try {
      const remembered = record("remembered");
      const fallback = record("fallback");

      expect(resolveContinueLastPatternLibraryRecord([fallback, remembered])?.patternKey).toBe("remembered");
      expect(resolveContinueLastPatternLibraryRecord([fallback])?.patternKey).toBe("fallback");
      expect(resolveContinueLastPatternLibraryRecord([])).toBeNull();
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
