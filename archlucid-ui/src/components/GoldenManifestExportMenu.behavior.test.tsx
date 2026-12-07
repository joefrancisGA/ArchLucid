import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { ManifestSummary } from "@/types/authority";

import { RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import { GoldenManifestExportMenu } from "./GoldenManifestExportMenu";

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: () => ({ data: null, isLoading: false, isError: false }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
}));

const manifestSummary: ManifestSummary = {
  manifestId: "manifest-1",
  runId: "11111111-1111-1111-1111-111111111111",
  createdUtc: "2026-01-01T00:00:00Z",
  manifestHash: "a".repeat(64),
  ruleSetId: "pack",
  ruleSetVersion: "1",
  decisionCount: 1,
  warningCount: 0,
  unresolvedIssueCount: 0,
  status: "Committed",
};

describe("GoldenManifestExportMenu (behavior)", () => {
  it("disables markdown export and surfaces exportBlockedReason (FND-116)", () => {
    render(
      <GoldenManifestExportMenu
        runId="11111111-1111-1111-1111-111111111111"
        manifestId="manifest-1"
        goldenManifestJson={{ decisions: [] }}
        manifestSummary={manifestSummary}
        buyerMarkdownAsPrimaryButton
        exportBlockedReason={RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE}
      />,
    );

    expect(screen.getByTestId("golden-manifest-export-blocked-reason")).toHaveTextContent(
      /unresolved evidence conflict/i,
    );
    expect(screen.getByTestId("golden-manifest-markdown-download-button")).toBeDisabled();
  });

  it("surfaces the same FND-116 export block on legacy menu layout (non-primary markdown)", () => {
    render(
      <GoldenManifestExportMenu
        runId="11111111-1111-1111-1111-111111111111"
        manifestId="manifest-1"
        goldenManifestJson={{ decisions: [] }}
        manifestSummary={manifestSummary}
        exportBlockedReason={RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE}
      />,
    );

    expect(screen.getByTestId("golden-manifest-export-blocked-reason")).toHaveTextContent(
      /unresolved evidence conflict/i,
    );
    expect(screen.getByTestId("golden-manifest-export-more-formats-trigger")).toBeDisabled();
    expect(screen.getByTestId("golden-manifest-export-disabled-while-blocked-select")).toHaveTextContent(
      /disabled/i,
    );
  });

  it("does not surface exportBlockedReason when export is not blocked (negative control)", () => {
    render(
      <GoldenManifestExportMenu
        runId="11111111-1111-1111-1111-111111111111"
        manifestId="manifest-1"
        goldenManifestJson={{ decisions: [] }}
        manifestSummary={manifestSummary}
        exportBlockedReason={null}
      />,
    );

    expect(screen.queryByTestId("golden-manifest-export-blocked-reason")).not.toBeInTheDocument();
  });
});