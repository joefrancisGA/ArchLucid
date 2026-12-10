import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { QuickDecisionSummaryFindingRow } from "@/components/quick-decision-summary/QuickDecisionSummaryFindingRow";
import type { QuickDecisionSummaryProps } from "@/components/quick-decision-summary/types";
import {
  applyVerifyHypothesesJobViewSort,
  VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY,
} from "@/lib/findings/finding-job-view";
import { isVerifyHypothesisReviewFinding } from "@/lib/review-quality/finding-quality-signals";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

const NEXT_ACTION = "Collect the effective inbound network rules for this endpoint.";

function investigationWireJson(nextAction: string): string {
  return JSON.stringify({
    properties: {
      [VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY]: JSON.stringify({
        schemaVersion: 1,
        publicPathToBusinessCriticalAsset: true,
        businessCriticality: "Production",
        nextAction,
      }),
    },
  });
}

function hypothesisFinding(
  overrides: Partial<QuickDecisionFinding> & Pick<QuickDecisionFinding, "findingId" | "findingOrder">,
): QuickDecisionFinding {
  const wireJson = overrides.aiReasoning?.wireJson ?? investigationWireJson(NEXT_ACTION);

  return {
    findingId: overrides.findingId,
    title: overrides.title ?? "Possible public path to production API",
    recommendation: overrides.recommendation ?? "Verify exposure hypothesis before finalize.",
    severityValue: overrides.severityValue ?? 2,
    findingOrder: overrides.findingOrder,
    aiReasoning: overrides.aiReasoning ?? { wireJson, reasoningTrace: "" },
    isMuted: overrides.isMuted ?? false,
    muteReason: overrides.muteReason ?? null,
    enforcementTier: overrides.enforcementTier ?? "PolicyViolation",
    humanReviewStatus: overrides.humanReviewStatus ?? 1,
    trustLabel: overrides.trustLabel ?? "Heuristic",
    evidenceRefCount: overrides.evidenceRefCount ?? 0,
    confidenceLevel: overrides.confidenceLevel ?? "Low",
  };
}

describe("verify-hypotheses investigation priority", () => {
  it("sorts eligible hypothesis first without changing severity or confidence fields", () => {
    const eligible = hypothesisFinding({ findingId: "eligible", findingOrder: 2, severityValue: 3, confidenceLevel: "Low" });
    const ordinary = hypothesisFinding({
      findingId: "ordinary",
      findingOrder: 1,
      severityValue: 1,
      confidenceLevel: "High",
      aiReasoning: {
        wireJson: JSON.stringify({
          properties: {
            "architectureIntelligence.adversarialLane": "AdversarialChallenge",
          },
        }),
        reasoningTrace: "",
      },
    });

    expect(isVerifyHypothesisReviewFinding(eligible)).toBe(true);
    expect(isVerifyHypothesisReviewFinding(ordinary)).toBe(true);

    const sorted = applyVerifyHypothesesJobViewSort([eligible, ordinary], "verify-hypotheses");

    expect(sorted.map((row) => row.findingId)).toEqual(["eligible", "ordinary"]);
    expect(sorted[0]?.severityValue).toBe(3);
    expect(sorted[0]?.confidenceLevel).toBe("Low");
    expect(sorted[1]?.severityValue).toBe(1);
    expect(sorted[1]?.confidenceLevel).toBe("High");
  });

  it("renders stored evidence request in verify-hypotheses view only", () => {
    const finding = hypothesisFinding({ findingId: "eligible", findingOrder: 0 });
    const baseProps: QuickDecisionSummaryProps = {
      runId: "run-1",
      findings: [finding],
      activeFindingJobView: "verify-hypotheses",
    };

    render(
      <QuickDecisionSummaryFindingRow
        props={baseProps}
        finding={finding}
        showTierBadge={false}
        canMutate={false}
        askFindingId={null}
        onToggleAskPanel={() => undefined}
        onViewReasoning={() => undefined}
        onMute={() => undefined}
      />,
    );

    expect(screen.getByTestId("verify-hypothesis-evidence-request-eligible")).toHaveTextContent(NEXT_ACTION);
  });

  it("leaves row order unchanged for other job views", () => {
    const eligible = hypothesisFinding({ findingId: "eligible", findingOrder: 2 });
    const ordinary = hypothesisFinding({
      findingId: "ordinary",
      findingOrder: 1,
      aiReasoning: { wireJson: "{}", reasoningTrace: "" },
    });

    const sorted = applyVerifyHypothesesJobViewSort([eligible, ordinary], "needs-my-decision");

    expect(sorted.map((row) => row.findingId)).toEqual(["eligible", "ordinary"]);
  });
});