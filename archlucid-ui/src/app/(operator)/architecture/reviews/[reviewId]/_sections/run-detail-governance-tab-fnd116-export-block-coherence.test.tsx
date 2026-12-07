import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import { RunDetailArtifactsExportsSection } from "./RunDetailArtifactsExportsSection";

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: () => ({ data: null, isLoading: false, isError: false }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
}));

const manifestSummary = {
  manifestId: "manifest-governance",
  runId: "run-governance-fnd116",
  createdUtc: "2026-01-01T00:00:00Z",
  manifestHash: "g".repeat(64),
  ruleSetId: "pack",
  ruleSetVersion: "1",
  decisionCount: 1,
  warningCount: 0,
  unresolvedIssueCount: 0,
  status: "Committed",
};

vi.mock("@/components/GoldenManifestExportMenu", () => ({
  GoldenManifestExportMenu: (props: { exportBlockedReason?: string | null }) => (
    <div data-testid="governance-tab-golden-export-block">{props.exportBlockedReason ?? ""}</div>
  ),
}));

describe("Governance tab deliverables FND-116 export block coherence", () => {
  it("surfaces the same evidence-conflict block line inside tabbed Governance exports", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-governance"
        runId="run-governance-fnd116"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        pagePrimaryOwnedElsewhere
        analysisCoverage={{
          reasonCodes: ["unresolved_evidence_conflict"],
          evidenceArtifactId: "snap-governance",
          state: "complete",
        }}
      />,
    );

    expect(screen.getByTestId("run-detail-review-export-blocked-reason")).toHaveTextContent(
      RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE,
    );
    expect(screen.getByTestId("governance-tab-golden-export-block")).toHaveTextContent(/unresolved evidence conflict/i);
  });
});