import { describe, expect, it } from "vitest";

import { parsePolicyPackCoverageProofDetail } from "./policy-pack-coverage-proof-detail";

describe("parsePolicyPackCoverageProofDetail", () => {
  it("returns null for empty detail", () => {
    expect(parsePolicyPackCoverageProofDetail(undefined)).toBeNull();
    expect(parsePolicyPackCoverageProofDetail("   ")).toBeNull();
  });

  it("parses headline-only detail", () => {
    const parsed = parsePolicyPackCoverageProofDetail(
      "All 2 in-scope pack assignment(s) have evaluation signals.",
    );

    expect(parsed?.headline).toContain("All 2");
    expect(parsed?.unprovenRuleSummaries).toEqual([]);
  });

  it("parses unproven rule bullet segments", () => {
    const parsed = parsePolicyPackCoverageProofDetail(
      "1 assigned pack(s) lack evaluation proof — evidence of scope, not compliance certification. Unproven rules: agent-registry-001 (GPI manifest): reason one; agent-gate-003 (SecureNow path): reason two.",
    );

    expect(parsed?.unprovenRuleSummaries).toHaveLength(2);
    expect(parsed?.unprovenRuleSummaries[0]).toContain("agent-registry-001");
    expect(parsed?.unprovenRuleSummaries[1]).toContain("agent-gate-003");
  });
});