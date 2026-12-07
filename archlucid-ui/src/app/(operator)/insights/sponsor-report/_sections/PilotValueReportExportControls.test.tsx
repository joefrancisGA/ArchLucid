import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PilotValueReportExportControls } from "./PilotValueReportExportControls";
import type { PilotValueReportPilotPageViewModel } from "./pilot-value-report-pilot-page-view-model";

vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(),
}));

function baseModel(overrides: Partial<PilotValueReportPilotPageViewModel> = {}): PilotValueReportPilotPageViewModel {
  return {
    fromUtc: "2026-01-01T00:00",
    setFromUtc: vi.fn(),
    toUtc: "2026-01-31T23:59",
    setToUtc: vi.fn(),
    periodPreset: "custom",
    setPeriodPreset: vi.fn(),
    applyPeriodPreset: vi.fn(),
    data: null,
    busy: false,
    exportBusy: false,
    emailBusy: false,
    error: null,
    load: vi.fn(),
    onDownloadReport: vi.fn(),
    onGenerateDocx: vi.fn(),
    onBoardPack: vi.fn(),
    docxBusy: false,
    boardBusy: false,
    canMutate: true,
    emailPreviewOpen: false,
    emailPreview: null,
    openEmailPreview: vi.fn(),
    closeEmailPreview: vi.fn(),
    confirmSendEmail: vi.fn(),
    includesSampleData: false,
    reportingTimezoneLabel: "UTC",
    ...overrides,
  };
}

describe("PilotValueReportExportControls", () => {
  it("disables custom period datetime inputs while the report is busy", () => {
    const periodControlsRef = { current: null };
    render(
      <PilotValueReportExportControls
        model={baseModel({ busy: true })}
        hasFinalizedReviews
        periodControlsRef={periodControlsRef}
      />,
    );

    const inputs = screen.getAllByDisplayValue(/2026-01/);
    expect(inputs).toHaveLength(2);
    for (const input of inputs) {
      expect(input).toBeDisabled();
    }
  });
});