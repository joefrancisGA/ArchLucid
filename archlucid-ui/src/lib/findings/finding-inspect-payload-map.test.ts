import { describe, expect, it } from "vitest";

import { mapFindingInspectApiPayload } from "@/lib/findings/finding-inspect-payload-map";

describe("mapFindingInspectApiPayload", () => {
  it("distinguishes omitted recommendations from a returned empty list", () => {
    const identity = { findingId: "f-1", runId: "run-1" };
    const omitted = mapFindingInspectApiPayload(identity);
    const empty = mapFindingInspectApiPayload({ ...identity, recommendedActions: [] });
    const present = mapFindingInspectApiPayload({ ...identity, recommendedActions: ["  Confirm ownership  "] });

    expect(omitted.recommendedActions).toEqual([]);
    expect(omitted.recommendedActionsReturned).toBe(false);
    expect(empty.recommendedActions).toEqual([]);
    expect(empty.recommendedActionsReturned).toBe(true);
    expect(present.recommendedActions).toEqual(["Confirm ownership"]);
    expect(present.recommendedActionsReturned).toBe(true);
  });

  it("preserves typed trust fields from the inspect wire model", () => {
    const mapped = mapFindingInspectApiPayload({
      findingId: "f-1",
      typedPayload: null,
      decisionRuleId: "rule-1",
      decisionRuleName: "Rule",
      evidence: [],
      recommendedActions: [],
      auditRowId: null,
      runId: "run-1",
      manifestVersion: null,
      trustLabel: "DeterministicRule",
      trustLabelReason: "Rule fired.",
    });

    expect(mapped.trustLabel).toBe("DeterministicRule");
    expect(mapped.trustLabelReason).toBe("Rule fired.");
  });

  it("marks when the evidence list was omitted vs returned empty", () => {
    const omitted = mapFindingInspectApiPayload({
      findingId: "f-1",
      typedPayload: null,
      decisionRuleId: null,
      decisionRuleName: null,
      recommendedActions: [],
      auditRowId: null,
      runId: "run-1",
      manifestVersion: null,
    });

    expect(omitted.evidence).toEqual([]);
    expect(omitted.evidenceListReturned).toBe(false);

    const empty = mapFindingInspectApiPayload({
      findingId: "f-1",
      typedPayload: null,
      decisionRuleId: null,
      decisionRuleName: null,
      evidence: [],
      recommendedActions: [],
      auditRowId: null,
      runId: "run-1",
      manifestVersion: null,
    });

    expect(empty.evidenceListReturned).toBe(true);
  });
});
