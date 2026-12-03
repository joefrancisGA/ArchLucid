import { describe, expect, it } from "vitest";

import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

import {
  deriveApprovedDecisionTitlesFromFindings,
  deriveFinalizeQualityScorecardInput,
} from "./finalize-quality-scorecard-from-findings";
import { parseUnverifiedAssumptions } from "./assumption-and-severity";

function sampleFinding(
  partial: Partial<QuickDecisionFinding> & Pick<QuickDecisionFinding, "findingId">,
): QuickDecisionFinding {
  return {
    findingId: partial.findingId,
    title: partial.title ?? "Sample finding",
    recommendation: partial.recommendation ?? "",
    severityValue: partial.severityValue ?? 1,
    findingOrder: partial.findingOrder ?? 0,
    isMuted: partial.isMuted ?? false,
    muteReason: partial.muteReason ?? null,
    enforcementTier: partial.enforcementTier ?? "Blocking",
    humanReviewStatus: partial.humanReviewStatus ?? null,
    trustLabel: partial.trustLabel ?? null,
    policyRuleId: partial.policyRuleId ?? null,
    evidenceRefCount: partial.evidenceRefCount ?? 0,
    confidenceLevel: partial.confidenceLevel ?? null,
    aiReasoning: partial.aiReasoning ?? {
      reasoningTrace: "",
      wireJson: "{}",
    },
  };
}

describe("finalize-quality-scorecard-from-findings", () => {
  it("counts open cannot-determine, verify-hypothesis, and coverage-gap job views", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "q1",
          title: "Cannot determine recovery target",
          recommendation: "Insufficient evidence to verify RTO",
          severityValue: 2,
          trustLabel: "Heuristic",
          evidenceRefCount: 0,
          aiReasoning: {
            reasoningTrace: "cannot determine failover path",
            wireJson: "{}",
          },
        }),
        sampleFinding({
          findingId: "h1",
          title: "Exploratory adversarial challenge",
          recommendation: "Verify before treating as publishable fact",
          severityValue: 2,
          trustLabel: "Heuristic",
          evidenceRefCount: 0,
        }),
        sampleFinding({
          findingId: "c1",
          title: "Uncovered requirement",
          recommendation: "No design decision for mandatory logging",
          policyRuleId: "requirement-coverage",
        }),
      ],
      0,
    );

    expect(input.openCannotDetermineCount).toBe(1);
    expect(input.openVerifyHypothesisCount).toBe(1);
    expect(input.uncoveredMandatoryRequirementCount).toBe(1);
  });

  it.each([
    ["FindingMergeConflict", "AcceptPrimary", 1],
    ["FindingMergeConflictResolved", "KeepBoth", 1],
    ["FindingMergeConflictResolved", "AcceptPrimary", 0],
    ["EvidenceContradiction", undefined, 1],
  ] as const)("keeps %s with recorded action %s aligned with the server gate", (findingType, resolution, expected) => {
    const finding = sampleFinding({
      findingId: "scoped-conflict",
      isMuted: true,
      humanReviewStatus: 2,
      policyRuleId: findingType === "EvidenceContradiction" ? "unresolved-evidence-contradiction" : "finding-merge-conflict",
      aiReasoning: {
        reasoningTrace: "",
        wireJson: JSON.stringify({
          findingType,
          latestDisposition: "Accepted",
          properties: { "findingMerge.resolutionAction": resolution },
        }),
      },
    });
    expect(deriveFinalizeQualityScorecardInput([finding], 0).openContradictionCount).toBe(expected);
  });

  it("counts open required-capability-coverage findings for TB-2346", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "cap1",
          title: "Required capabilities are not fully evidenced",
          aiReasoning: {
            reasoningTrace: "",
            wireJson: JSON.stringify({
              engineType: "required-capability-coverage",
              findingType: "RequiredCapabilityCoverageFinding",
            }),
          },
        }),
        sampleFinding({
          findingId: "cap2",
          title: "Required capabilities are not fully evidenced",
          isMuted: true,
          aiReasoning: {
            reasoningTrace: "",
            wireJson: JSON.stringify({ engineType: "required-capability-coverage" }),
          },
        }),
      ],
      0,
    );

    expect(input.missingRequiredCapabilityCount).toBe(1);
  });

  it("counts deferred and contradiction job views", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "d1",
          title: "Cannot determine recovery target",
          aiReasoning: {
            reasoningTrace: "",
            wireJson: JSON.stringify({ latestDisposition: "Deferred" }),
          },
        }),
        sampleFinding({
          findingId: "c1",
          title: "Diagram contradicts narrative on ingress",
          recommendation: "Opposite conclusion on shared evidence",
        }),
      ],
      0,
    );

    expect(input.openDeferredCount).toBe(1);
    expect(input.openContradictionCount).toBe(1);
  });

  it("derives blocking finding count from live rows when manifest metric is zero", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "b1",
          severityValue: 2,
        }),
      ],
      0,
    );

    expect(input.blockingFindingCount).toBe(1);
  });

  it("does not count cannot-determine findings as uncovered mandatory requirements", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "q1",
          title: "Cannot determine recovery target",
          recommendation: "Insufficient evidence to verify RTO",
          severityValue: 2,
          trustLabel: "Heuristic",
          evidenceRefCount: 0,
          aiReasoning: {
            reasoningTrace: "cannot determine failover path",
            wireJson: "{}",
          },
        }),
      ],
      0,
    );

    expect(input.openCannotDetermineCount).toBe(1);
    expect(input.uncoveredMandatoryRequirementCount).toBe(0);
  });

  it("does not count approved cannot-determine findings toward finalize blockers", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "q1",
          title: "Cannot determine recovery target",
          recommendation: "Insufficient evidence to verify RTO",
          severityValue: 2,
          humanReviewStatus: 2,
          trustLabel: "Heuristic",
          evidenceRefCount: 0,
          aiReasoning: {
            reasoningTrace: "cannot determine failover path",
            wireJson: "{}",
          },
        }),
      ],
      0,
    );

    expect(input.openCannotDetermineCount).toBe(0);
  });

  it("counts all unverified assumptions when existential assumptions are present", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "a1",
          title: "RTO assumption not documented",
          recommendation: "Recovery target is assumed without evidence",
        }),
        sampleFinding({
          findingId: "a2",
          title: "Assumption about logging retention",
          recommendation: "Logging retention period is assumed",
        }),
        sampleFinding({
          findingId: "a3",
          title: "Assumption about API auth model",
          recommendation: "Auth model is assumed from intake notes",
        }),
        sampleFinding({
          findingId: "a4",
          title: "Assumption about region failover",
          recommendation: "Failover region is assumed",
        }),
      ],
      0,
    );

    expect(input.unverifiedAssumptionCount).toBe(4);
  });

  it("does not count approved assumption findings toward finalize assumption totals", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "a1",
          title: "Assumption about cache",
          humanReviewStatus: 2,
        }),
        sampleFinding({
          findingId: "a2",
          title: "Assumption about API versioning",
          humanReviewStatus: 2,
        }),
        sampleFinding({
          findingId: "a3",
          title: "Assumption about auth",
          humanReviewStatus: 2,
        }),
      ],
      0,
    );

    expect(input.unverifiedAssumptionCount).toBe(0);
  });

  it("does not count approved low-confidence findings toward extraction fidelity blockers", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "f1",
          title: "Critical field extracted with low confidence",
          severityValue: 2,
          humanReviewStatus: 2,
          confidenceLevel: "Low",
        }),
      ],
      0,
    );

    expect(input.lowExtractionConfidenceCount).toBe(0);
  });

  it("counts titleless assumption findings toward finalize assumption totals", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "a1",
          title: "Assumption about cache",
          recommendation: "",
        }),
        sampleFinding({
          findingId: "a2",
          title: "Assumption about API versioning",
          recommendation: "",
        }),
        sampleFinding({
          findingId: "a3",
          title: "",
          recommendation: "Unverified assumption about encryption at rest",
        }),
      ],
      0,
    );

    expect(input.unverifiedAssumptionCount).toBe(3);
  });

  it("counts assumption findings when assumption language is only in reasoning trace", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "a-trace",
          title: "",
          recommendation: "",
          aiReasoning: {
            reasoningTrace: "Unverified assumption about regional failover",
            wireJson: "{}",
          },
        }),
      ],
      0,
    );

    expect(input.unverifiedAssumptionCount).toBe(1);
  });

  it("counts unresolved high-severity findings without disposition", () => {
    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "h1",
          severityValue: 2,
        }),
        sampleFinding({
          findingId: "h2",
          severityValue: 3,
          humanReviewStatus: 2,
        }),
      ],
      0,
    );

    expect(input.unresolvedHighSeverityDispositionCount).toBe(1);
  });

  it("derives approved decision titles from approved human review rows", () => {
    const titles = deriveApprovedDecisionTitlesFromFindings([
      sampleFinding({
        findingId: "d1",
        title: "Approved API gateway decision",
        humanReviewStatus: 2,
      }),
    ]);

    expect(titles).toEqual(["Approved API gateway decision"]);
  });

  it("derives approved decision titles from disposition-accepted findings", () => {
    const titles = deriveApprovedDecisionTitlesFromFindings([
      sampleFinding({
        findingId: "d2",
        title: "Accepted regional failover decision",
        humanReviewStatus: null,
        aiReasoning: {
          reasoningTrace: "",
          wireJson: JSON.stringify({ latestDisposition: "Accepted" }),
        },
      }),
    ]);

    expect(titles).toEqual(["Accepted regional failover decision"]);
  });

  it("subtracts acknowledged assumptions from finalize totals", () => {
    const assumptions = parseUnverifiedAssumptions([
      "Assumption about cache",
      "Assumption about API versioning",
    ]);
    const acknowledged = new Set([assumptions[0]?.id ?? ""]);

    const input = deriveFinalizeQualityScorecardInput(
      [
        sampleFinding({
          findingId: "a1",
          title: "Assumption about cache",
        }),
        sampleFinding({
          findingId: "a2",
          title: "Assumption about API versioning",
        }),
      ],
      0,
      { acknowledgedAssumptionIds: acknowledged },
    );

    expect(input.unverifiedAssumptionCount).toBe(1);
  });

  it("counts skipped MUST questions from the transparency trail", () => {
    const input = deriveFinalizeQualityScorecardInput([], 0, {
      transparencyTrail: {
        asserted: [],
        inferred: [],
        skipped: [
          { questionKey: "q1", tier: "Must" },
          { questionKey: "q2", tier: "Should" },
          { questionKey: "q3", tier: "Must" },
        ],
      },
    });

    expect(input.skippedMustCount).toBe(2);
  });

  it("does not count SHOULD-only skips as blocked MUST questions", () => {
    const input = deriveFinalizeQualityScorecardInput([], 0, {
      transparencyTrail: {
        asserted: [],
        inferred: [],
        skipped: [{ questionKey: "q-should", tier: "Should" }],
      },
    });

    expect(input.skippedMustCount).toBe(0);
  });

  it("keeps skipped MUST count at zero when no trail is supplied", () => {
    const input = deriveFinalizeQualityScorecardInput([], 0);

    expect(input.skippedMustCount).toBe(0);
  });
});
