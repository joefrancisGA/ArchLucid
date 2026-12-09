import { describe, expect, it } from "vitest";

import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

import {
  countFindingsAwaitingAction,
  countFindingsBySeverity,
  countOpenFindings,
  deriveHighestFindingSeverityLabel,
  deriveHighestUnresolvedSeverityLabel,
} from "./finding-metrics";

function sampleFinding(
  partial: Partial<QuickDecisionFinding> & Pick<QuickDecisionFinding, "findingId">,
): QuickDecisionFinding {
  return {
    findingId: partial.findingId,
    title: partial.title ?? "Sample finding",
    recommendation: partial.recommendation ?? "",
    severityValue: partial.severityValue === undefined ? 1 : partial.severityValue,
    findingOrder: partial.findingOrder ?? 0,
    isMuted: partial.isMuted ?? false,
    muteReason: partial.muteReason ?? null,
    enforcementTier: partial.enforcementTier ?? "Blocking",
    humanReviewStatus: partial.humanReviewStatus ?? null,
    aiReasoning: partial.aiReasoning ?? {
      reasoningTrace: "",
      wireJson: "{}",
    },
  };
}

describe("finding-metrics", () => {
  it("does not count disposition-accepted findings as open", () => {
    const openCount = countOpenFindings([
      sampleFinding({
        findingId: "f-open",
        title: "Still needs a decision",
        humanReviewStatus: 1,
      }),
      sampleFinding({
        findingId: "f-accepted",
        title: "Accepted regional failover decision",
        humanReviewStatus: null,
        aiReasoning: {
          reasoningTrace: "",
          wireJson: JSON.stringify({ latestDisposition: "Accepted" }),
        },
      }),
    ]);

    expect(openCount).toBe(1);
  });

  it("does not count disposition-accepted high-severity findings as awaiting action", () => {
    const awaitingActionCount = countFindingsAwaitingAction([
      sampleFinding({
        findingId: "f-accepted-high",
        severityValue: 2,
        humanReviewStatus: null,
        aiReasoning: {
          reasoningTrace: "",
          wireJson: JSON.stringify({ latestDisposition: "Accepted" }),
        },
      }),
    ]);

    expect(awaitingActionCount).toBe(0);
  });

  it("reports Error as the highest label when severity 2 is the top open finding", () => {
    expect(
      deriveHighestUnresolvedSeverityLabel([
        sampleFinding({ findingId: "f-error", severityValue: 2 }),
      ]),
    ).toBe("Error");
  });

  it("reports Info as the highest label when severity 0 is the top open finding", () => {
    expect(
      deriveHighestUnresolvedSeverityLabel([
        sampleFinding({ findingId: "f-info", severityValue: 0 }),
      ]),
    ).toBe("Info");
  });

  it("does not include findings with missing severity in numeric severity counts", () => {
    expect(
      countFindingsBySeverity([
        sampleFinding({ findingId: "f-unknown", severityValue: null }),
        sampleFinding({ findingId: "f-low", severityValue: 0 }),
      ]),
    ).toEqual({ critical: 0, high: 0, medium: 0, low: 0, info: 1 });
  });

  it("labels stored Low severity without reviewer label in the decision snapshot", () => {
    expect(
      deriveHighestUnresolvedSeverityLabel([
        sampleFinding({ findingId: "f-stored-low", severityValue: -1 }),
      ]),
    ).toBe("Stored severity Low has no reviewer label.");
    expect(
      deriveHighestFindingSeverityLabel(
        [sampleFinding({ findingId: "f-stored-low", severityValue: -1 })],
        null,
      ),
    ).toBe("Stored severity Low has no reviewer label.");
  });

  it("labels unrecognized stored severity without reviewer label", () => {
    expect(
      deriveHighestUnresolvedSeverityLabel([
        sampleFinding({ findingId: "f-nine", severityValue: 9 }),
      ]),
    ).toBe("Severity was stored without a reviewer label.");
  });

  it("does not count unrecognized severity values as low", () => {
    expect(
      countFindingsBySeverity([
        sampleFinding({ findingId: "f-unrecognized", severityValue: -1 }),
        sampleFinding({ findingId: "f-low", severityValue: 0 }),
      ]),
    ).toEqual({ critical: 0, high: 0, medium: 0, low: 0, info: 1 });
  });

  it("does not count muted findings in severity counts or awaiting-action totals", () => {
    expect(
      countFindingsBySeverity([
        sampleFinding({ findingId: "f-muted-critical", severityValue: 3, isMuted: true }),
        sampleFinding({ findingId: "f-open-info", severityValue: 0 }),
      ]),
    ).toEqual({ critical: 0, high: 0, medium: 0, low: 0, info: 1 });

    expect(
      countFindingsAwaitingAction([
        sampleFinding({ findingId: "f-muted-high", severityValue: 2, isMuted: true }),
      ]),
    ).toBe(0);
  });

  it("counts Pending review and Rejected human review states as awaiting action", () => {
    expect(
      countFindingsAwaitingAction([
        sampleFinding({ findingId: "f-pending", severityValue: 0, humanReviewStatus: 1 }),
        sampleFinding({ findingId: "f-rejected", severityValue: 0, humanReviewStatus: 3 }),
        sampleFinding({ findingId: "f-approved-low", severityValue: 0, humanReviewStatus: 2 }),
      ]),
    ).toBe(2);
  });
});
