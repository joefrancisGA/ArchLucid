import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailArtifactsExportsSection } from "./RunDetailArtifactsExportsSection";
import {
  RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE,
  assertRunDetailTabFnd116ExportBlockCoherence,
  runDetailFnd116CoherenceManifestSummary,
} from "./run-detail-fnd116-export-block-coherence-test-helpers";

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: () => ({ data: null, isLoading: false, isError: false }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
}));

const manifestSummary = runDetailFnd116CoherenceManifestSummary("manifest-evidence", "run-evidence-fnd116");

vi.mock("@/components/GoldenManifestExportMenu", () => ({
  GoldenManifestExportMenu: (props: { exportBlockedReason?: string | null }) => (
    <div data-testid="evidence-tab-golden-export-block">{props.exportBlockedReason ?? ""}</div>
  ),
}));

describe("Evidence tab deliverables FND-116 export block coherence", () => {
  it("surfaces the same evidence-conflict block line inside tabbed Evidence exports", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-evidence"
        runId="run-evidence-fnd116"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        pagePrimaryOwnedElsewhere
        analysisCoverage={RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE}
      />,
    );

    assertRunDetailTabFnd116ExportBlockCoherence(screen, "evidence-tab-golden-export-block");
  });
});