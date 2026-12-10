import { describe, expect, it } from "vitest";

import { getDecisionGradeFindingProvenanceViolations } from "./decision-grade-finding-provenance-validator";

describe("getDecisionGradeFindingProvenanceViolations (FC-38)", () => {
  it("returns no violations for an empty snapshot", () => {
    expect(getDecisionGradeFindingProvenanceViolations({ findings: [] })).toEqual([]);
    expect(getDecisionGradeFindingProvenanceViolations(null)).toEqual([]);
  });

  it("skips malformed finding rows without a finding id", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingType: "PolicyViolation",
          classification: "DecisionGradeFinding",
        },
        null,
      ],
    });

    expect(violations).toHaveLength(0);
  });

  it("exempts checklist coverage findings", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "check-1",
          findingType: "Hygiene",
          classification: "ChecklistCoverage",
        },
      ],
    });

    expect(violations).toHaveLength(0);
  });

  it("accepts agent findings with non-empty citation provenance", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "agent-ok",
          findingType: "AgentArchitectureFinding-Compliance",
          classification: "DecisionGradeFinding",
          trace: { citations: ["doc://policy-pack/section-4"] },
        },
      ],
    });

    expect(violations).toHaveLength(0);
  });

  it("requires agent citation provenance", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "agent-1",
          findingType: "AgentArchitectureFinding-Compliance",
          classification: "DecisionGradeFinding",
          trace: { citations: [] },
        },
      ],
    });

    expect(violations).toContain(
      "Finding 'agent-1' (AgentArchitectureFinding-Compliance) lacks agent citation provenance.",
    );
  });

  it("allows typed engine findings with nodes and rules", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "engine-1",
          findingType: "TopologyGap",
          classification: "DecisionGradeFinding",
          relatedNodeIds: ["node-1"],
          trace: { rulesApplied: ["topology-gap-rule"] },
        },
      ],
    });

    expect(violations).toHaveLength(0);
  });

  it("requires resolvable source pointer for evidence-backed findings (LN-005)", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "evidence-1",
          findingType: "PolicyViolation",
          classification: "DecisionGradeFinding",
          relatedNodeIds: ["node-1"],
          trace: { rulesApplied: ["rule-1"], citations: [] },
          payload: { trustLabel: "EvidenceBacked" },
        },
      ],
    });

    expect(violations).toContain(
      "Finding 'evidence-1' (PolicyViolation) is evidence-backed but lacks a resolvable source pointer.",
    );
  });

  it("blocks decision-grade findings without typed-engine provenance", () => {
    const violations = getDecisionGradeFindingProvenanceViolations({
      findings: [
        {
          findingId: "finding-1",
          findingType: "PolicyViolation",
          classification: "DecisionGradeFinding",
        },
      ],
    });

    expect(violations).toContain("Finding 'finding-1' (PolicyViolation) lacks typed-engine provenance.");
  });
});
