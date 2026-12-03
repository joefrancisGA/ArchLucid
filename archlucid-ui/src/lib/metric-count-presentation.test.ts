import { describe, expect, it } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import {
  assertReviewFindingsGovernanceParity,
  buildGovernanceFindingsQueueHref,
  countGovernanceRowsMatchingFilter,
  formatMetricCountHeadline,
  formatMetricCountScopeLabel,
  formatMetricCountScopeLabelFromPresentation,
  reviewFindingsGovernanceQueuePresentation,
  workspaceOpenFindingsPresentation,
  operatorHomeActiveReviewsPresentation,
  operatorHomeFinalizedPackagesPresentation,
  governanceRegisterMetricNoun,
} from "@/lib/metric-count-presentation";

function sampleRow(
  overrides: Partial<GovernanceFindingQueueRow> & Pick<GovernanceFindingQueueRow, "findingId">,
): GovernanceFindingQueueRow {
  return {
    runId: "run-1",
    runLabel: "Run 1",
    manifestId: "manifest-1",
    title: "Sample",
    severity: "High",
    category: "Security",
    status: "Open",
    recommended: "Remediate",
    recordKind: "finding",
    ...overrides,
  };
}

it("uses neutral owner wording for no-owner counts", () => {
  expect(governanceRegisterMetricNoun("no-owner", 2, "pending owners")).toBe("findings without an owner");
});

describe("metric-count-presentation", () => {
  it("formats operator home open findings with workspace + open filter scope", () => {
    const presentation = workspaceOpenFindingsPresentation(12);

    expect(formatMetricCountScopeLabel(presentation.dimensions, { noun: presentation.noun })).toBe("");
    expect(formatMetricCountScopeLabelFromPresentation(presentation)).toBe("this workspace · open");
    expect(formatMetricCountHeadline(presentation)).toBe("12 open findings · this workspace · open");
    expect(presentation.href).toBe("/governance/findings?filter=open");
  });

  it("formats operator home review inventory counts without workspace scope suffix", () => {
    const active = operatorHomeActiveReviewsPresentation(2);
    const finalized = operatorHomeFinalizedPackagesPresentation(3);

    expect(formatMetricCountScopeLabel(active.dimensions, { noun: active.noun })).toBe("");
    expect(formatMetricCountScopeLabel(finalized.dimensions, { noun: finalized.noun })).toBe("finalized");
    expect(formatMetricCountHeadline(active)).toBe("2 active reviews");
    expect(formatMetricCountHeadline(finalized)).toBe("3 sealed review records · finalized");
    expect(active.href).toBe("/architecture/reviews?filter=Active");
    expect(finalized.href).toBe("/architecture/reviews?filter=finalized");
  });

  it("builds governance queue hrefs with run scope and filter", () => {
    expect(buildGovernanceFindingsQueueHref({ runId: "run-abc", filter: "all" })).toBe(
      "/governance/findings?runId=run-abc",
    );
    expect(reviewFindingsGovernanceQueuePresentation("run-abc", 3).href).toBe(
      "/governance/findings?runId=run-abc",
    );
  });

  it("counts governance rows for the same filter contract as the queue UI", () => {
    const rows = [
      sampleRow({ findingId: "f-1", status: "Open" }),
      sampleRow({ findingId: "f-2", status: "Closed", recordKind: "decision" }),
      sampleRow({ findingId: "f-3", runId: "run-2", status: "Open" }),
    ];

    expect(countGovernanceRowsMatchingFilter(rows, "open", "run-1")).toBe(1);
  });

  it("asserts review-detail finding parity against governance finding rows only", () => {
    const rows = [
      sampleRow({ findingId: "f-1" }),
      sampleRow({ findingId: "f-2" }),
      sampleRow({ findingId: "d-1", recordKind: "decision" }),
    ];

    const parity = assertReviewFindingsGovernanceParity({
      reviewFindingCount: 2,
      rows,
      runId: "run-1",
    });

    expect(parity.matches).toBe(true);
    expect(parity.governanceFindingCount).toBe(2);
  });

  it("fails parity when governance queue includes extra finding rows for the review", () => {
    const rows = [
      sampleRow({ findingId: "f-1" }),
      sampleRow({ findingId: "f-2" }),
      sampleRow({ findingId: "f-3" }),
    ];

    const parity = assertReviewFindingsGovernanceParity({
      reviewFindingCount: 2,
      rows,
      runId: "run-1",
    });

    expect(parity.matches).toBe(false);
  });
});
