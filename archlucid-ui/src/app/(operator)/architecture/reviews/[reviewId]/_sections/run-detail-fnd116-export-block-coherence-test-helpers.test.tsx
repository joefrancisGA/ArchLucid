import { render } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import { runDetailDeliverablesEvidenceConflictExportBlockedReason } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import {
  RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE,
  assertRunDetailTabFnd116ExportBlockCoherence,
} from "./run-detail-fnd116-export-block-coherence-test-helpers";

describe("run-detail FND-116 export block coherence test helpers", () => {
  it("pins the shared conflict coverage fixture to the canonical blocked line helper", () => {
    const blocked = runDetailDeliverablesEvidenceConflictExportBlockedReason(RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE);
    expect(blocked).not.toBeNull();
    expect(blocked).toMatch(/unresolved evidence conflict/i);
  });

  it("assert helper requires both blocked-reason and golden-export test ids", () => {
    const view = render(
      <>
        <div data-testid="run-detail-review-export-blocked-reason">
          {RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE}
        </div>
        <div data-testid="fnd116-golden-export">Unresolved evidence conflict blocks export.</div>
      </>,
    );

    expect(() => assertRunDetailTabFnd116ExportBlockCoherence(view, "fnd116-golden-export")).not.toThrow();
  });
});