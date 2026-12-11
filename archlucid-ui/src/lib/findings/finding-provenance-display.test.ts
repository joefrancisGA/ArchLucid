import { describe, expect, it } from "vitest";

import {
  aggregateFindingProvenance,
  deriveFindingTrustLabelName,
  formatFindingProvenanceAggregateLine,
  mapFindingTrustLabelToProvenance,
  normalizeFindingTrustLabelName,
  resolveFindingProvenance,
  type FindingTrustLabelName,
  FINDING_PROVENANCE_ORIGIN_EXPLANATIONS,
} from "@/lib/findings/finding-provenance-display";

const ALL_LABELS: readonly FindingTrustLabelName[] = [
  "EvidenceBacked",
  "Estimated",
  "Heuristic",
  "SimulatorDerived",
  "RealModel",
  "Degraded",
  "MissingCitation",
  "DeterministicFallback",
  "DeterministicRule",
] as const;

describe("mapFindingTrustLabelToProvenance", () => {
  it.each([
    ["DeterministicFallback", "Deterministic fallback", "Not applicable"],
    ["DeterministicRule", "Deterministic rule", "Not applicable"],
    ["RealModel", "RealModel", "Grounding was not stored."],
    ["EvidenceBacked", "AI-generated", "Evidence-backed"],
    ["Estimated", "AI-generated", "Estimated"],
    ["Heuristic", "Heuristic", "Ungrounded"],
    ["Degraded", "AI-generated", "Degraded"],
    ["SimulatorDerived", "Simulated", "Not applicable"],
    ["MissingCitation", "MissingCitation", "Ungrounded"],
  ] as const)("maps %s → %s / %s", (label, origin, grounding) => {
    expect(mapFindingTrustLabelToProvenance(label)).toEqual({ origin, grounding });
  });

  it("covers every FindingTrustLabel name", () => {
    expect(ALL_LABELS).toHaveLength(9);

    for (const label of ALL_LABELS) {
      const display = mapFindingTrustLabelToProvenance(label);
      expect(display.origin.length).toBeGreaterThan(0);
      expect(display.grounding.length).toBeGreaterThan(0);
      expect(FINDING_PROVENANCE_ORIGIN_EXPLANATIONS[display.origin].length).toBeGreaterThan(0);
    }
  });
});

describe("normalizeFindingTrustLabelName", () => {
  it("accepts PascalCase and kebab-case wire forms", () => {
    expect(normalizeFindingTrustLabelName("EvidenceBacked")).toBe("EvidenceBacked");
    expect(normalizeFindingTrustLabelName("evidence-backed")).toBe("EvidenceBacked");
    expect(normalizeFindingTrustLabelName("deterministic_fallback")).toBe("DeterministicFallback");
  });

  it("returns null for unknown values", () => {
    expect(normalizeFindingTrustLabelName("")).toBeNull();
    expect(normalizeFindingTrustLabelName("not-a-label")).toBeNull();
    expect(normalizeFindingTrustLabelName(null)).toBeNull();
  });
});

describe("deriveFindingTrustLabelName", () => {
  it("prefers an explicit trust label", () => {
    expect(
      deriveFindingTrustLabelName({
        trustLabel: "RealModel",
        policyRuleId: "rule-1",
        evidenceRefCount: 0,
      }),
    ).toBe("RealModel");
  });

  it("preserves missing labels when only a policy rule id is present", () => {
    expect(deriveFindingTrustLabelName({ policyRuleId: "cis-az-001" })).toBe("NotStored");
  });

  it("preserves missing labels when the parent review is simulator-mode", () => {
    expect(deriveFindingTrustLabelName({ isSimulatorRun: true, evidenceRefCount: 2 })).toBe("NotStored");
  });

  it("preserves missing labels when evidence and confidence are present", () => {
    expect(deriveFindingTrustLabelName({ evidenceRefCount: 2, confidenceLevel: "High" })).toBe("NotStored");
    expect(deriveFindingTrustLabelName({ evidenceRefCount: 1, confidenceLevel: "Low" })).toBe("NotStored");
    expect(deriveFindingTrustLabelName({ evidenceRefCount: 0, confidenceLevel: "Low" })).toBe("NotStored");
    expect(deriveFindingTrustLabelName({ evidenceRefCount: 0 })).toBe("NotStored");
  });
});

describe("aggregateFindingProvenance", () => {
  it("formats a quiet scorecard line", () => {
    const counts = aggregateFindingProvenance([
      { trustLabel: "DeterministicRule", policyRuleId: "r1" },
      { trustLabel: "DeterministicRule", policyRuleId: "r2" },
      { trustLabel: "EvidenceBacked", evidenceRefCount: 2, confidenceLevel: "High" },
      { trustLabel: "EvidenceBacked", evidenceRefCount: 1, confidenceLevel: "High" },
      { trustLabel: "Heuristic", evidenceRefCount: 0, confidenceLevel: "Low" },
    ]);

    expect(counts).toEqual({
      total: 5,
      deterministicRule: 2,
      deterministicFallback: 0,
      aiGenerated: 2,
      aiEvidenceBacked: 2,
      simulated: 0,
      heuristic: 1,
      missingCitation: 0,
      realModel: 0,
      trustLabelNotStored: 0,
    });
    expect(formatFindingProvenanceAggregateLine(counts)).toBe(
      "5 findings — 2 from deterministic rules, 2 AI-generated (2 evidence-backed), 1 heuristic",
    );
  });

  it("returns null for an empty aggregate", () => {
    expect(formatFindingProvenanceAggregateLine(aggregateFindingProvenance([]))).toBeNull();
  });

  it("counts deterministic fallback separately from policy rules", () => {
    const counts = aggregateFindingProvenance([
      { trustLabel: "DeterministicRule", policyRuleId: "r1" },
      { trustLabel: "DeterministicFallback" },
    ]);

    expect(counts).toEqual({
      total: 2,
      deterministicRule: 1,
      deterministicFallback: 1,
      aiGenerated: 0,
      aiEvidenceBacked: 0,
      simulated: 0,
      heuristic: 0,
      missingCitation: 0,
      realModel: 0,
      trustLabelNotStored: 0,
    });
    expect(formatFindingProvenanceAggregateLine(counts)).toBe(
      "2 findings — 1 from deterministic rule, 1 deterministic fallback",
    );
  });

  it("does not count missing trust labels as AI-generated", () => {
    const counts = aggregateFindingProvenance([{ evidenceRefCount: 0 }, { trustLabel: "RealModel" }]);

    expect(counts.trustLabelNotStored).toBe(1);
    expect(counts.realModel).toBe(1);
    expect(counts.aiGenerated).toBe(0);
    expect(formatFindingProvenanceAggregateLine(counts)).toContain("trust label was not stored");
    expect(formatFindingProvenanceAggregateLine(counts)).toContain("RealModel (grounding was not stored)");
  });
});

describe("resolveFindingProvenance", () => {
  it("uses grounding omission copy when the trust label is missing", () => {
    expect(resolveFindingProvenance({})).toEqual({
      origin: "Trust label was not stored",
      grounding: "Grounding was not stored.",
    });
  });

  it("preserves wire trust label for EvidenceBacked without inferring extra grounding", () => {
    expect(resolveFindingProvenance({ trustLabel: "EvidenceBacked", evidenceRefCount: 2 })).toEqual({
      origin: "AI-generated",
      grounding: "Evidence-backed",
    });
  });
});
