import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AdvisoryScanForm } from "@/components/advisory/AdvisoryScanForm";
import {
  ADVISORY_SCANS_MANUAL_ID_BASELINE_PLACEHOLDER,
  ADVISORY_SCANS_MANUAL_ID_TARGET_PLACEHOLDER,
} from "@/lib/advisory-copy";

vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/advisory/scans",
  useRouter: () => ({
    replace: vi.fn(),
  }),
  useSearchParams: () =>
    new URLSearchParams("advisoryScansCantFindReviewOpen=1&advisoryScansManualIdAdminOpen=1"),
}));

describe("AdvisoryScanForm manual ID fields", () => {
  it("labels admin manual run ID inputs for assistive tech", () => {
    render(
      <AdvisoryScanForm
        bootstrappedRunId=""
        reviewSelected
        loading={false}
        runId=""
        setRunId={vi.fn()}
        compareToRunId=""
        setCompareToRunId={vi.fn()}
        isAdminCaller
        advisoryScanChecklistSteps={[]}
        advisoryScanChecklistEmphasizedStepId=""
        generateDisabledHintId="hint"
        generateDisabledReason={null}
        onGenerate={vi.fn()}
        onRefreshSaved={vi.fn()}
      />,
    );

    expect(screen.getByLabelText(ADVISORY_SCANS_MANUAL_ID_TARGET_PLACEHOLDER)).toBeInTheDocument();
    expect(screen.getByLabelText(ADVISORY_SCANS_MANUAL_ID_BASELINE_PLACEHOLDER)).toBeInTheDocument();
  });
});