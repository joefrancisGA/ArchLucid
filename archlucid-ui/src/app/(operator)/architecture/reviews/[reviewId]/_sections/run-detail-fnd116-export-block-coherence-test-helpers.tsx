import { type Screen } from "@testing-library/react";
import { expect } from "vitest";

import { RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

export const RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE = {
  reasonCodes: ["unresolved_evidence_conflict"],
  evidenceArtifactId: "snap-fnd116-coherence",
  state: "complete",
} as const;

export function runDetailFnd116CoherenceManifestSummary(manifestId: string, runId: string) {
  return {
    manifestId,
    runId,
    createdUtc: "2026-01-01T00:00:00Z",
    manifestHash: "f".repeat(64),
    ruleSetId: "pack",
    ruleSetVersion: "1",
    decisionCount: 1,
    warningCount: 0,
    unresolvedIssueCount: 0,
    status: "Committed",
  };
}

export function assertRunDetailTabFnd116ExportBlockCoherence(
  view: Screen,
  goldenExportTestId: string,
): void {
  expect(view.getByTestId("run-detail-review-export-blocked-reason")).toHaveTextContent(
    RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE,
  );
  expect(view.getByTestId(goldenExportTestId)).toHaveTextContent(/unresolved evidence conflict/i);
}