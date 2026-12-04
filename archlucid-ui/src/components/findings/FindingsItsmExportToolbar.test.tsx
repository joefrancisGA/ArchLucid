import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => "/architecture/reviews/r1/findings",
  });
});

import { FindingsItsmExportToolbar } from "@/components/findings/FindingsItsmExportToolbar";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

vi.mock("@/lib/api/bulk-finding-export-holds-api", () => ({
  loadBulkFindingExportHolds: async (_runId: string, rows: readonly QuickDecisionFinding[]) =>
    rows.map(row => row.findingId === "f-held" ? { ...row, temporalConclusionHold: "unknown" } : row),
}));

function finding(overrides: Partial<QuickDecisionFinding>): QuickDecisionFinding {
  return {
    findingId: "f-default",
    title: "Finding",
    recommendation: "Fix it.",
    severityValue: 1,
    findingOrder: 0,
    aiReasoning: { wireJson: "{}", reasoningTrace: "" },
    isMuted: false,
    muteReason: null,
    enforcementTier: "PolicyViolation",
    confidenceLevel: "High",
    ...overrides,
  };
}

describe("FindingsItsmExportToolbar", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("labels export scope when collapsed advisory notes are excluded from the payload", () => {
    render(
      <FindingsItsmExportToolbar
        runId="run-1"
        findings={[
          finding({
            findingId: "f-policy",
            enforcementTier: "PolicyViolation",
            classification: "DecisionGradeFinding",
          }),
        ]}
        totalFindingCount={2}
        compact
      />,
    );

    expect(screen.getByText(/Exporting 1 rendered card — 1 advisory note collapsed/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Export 1 rendered CSV" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Export 1 rendered JSON" })).toBeInTheDocument();
  });

  it("labels export buttons when total finding count is omitted", () => {
    render(
      <FindingsItsmExportToolbar
        runId="run-1"
        findings={[
          finding({
            findingId: "f-policy",
            enforcementTier: "PolicyViolation",
            classification: "DecisionGradeFinding",
          }),
        ]}
        compact
      />,
    );

    expect(
      screen.getByRole("button", { name: "Export 1 shown CSV. Total finding count was not stored." }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("button", { name: "Export 1 shown JSON. Total finding count was not stored." }),
    ).toBeInTheDocument();
  });

  it("labels checklist coverage omitted from ITSM export", () => {
    render(
      <FindingsItsmExportToolbar
        runId="run-1"
        findings={[
          finding({ findingId: "f-policy", enforcementTier: "PolicyViolation", classification: "DecisionGradeFinding" }),
          finding({ findingId: "f-checklist", enforcementTier: "Advisory", classification: "ChecklistCoverage" }),
        ]}
        compact
      />,
    );

    expect(
      screen.getByText("Exporting 1 decision-grade finding (1 checklist coverage omitted)."),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("button", { name: "Export 1 shown CSV. Total finding count was not stored." }),
    ).toBeInTheDocument();
  });

  it("downloads only the decision-grade finding from a sealed review as JSON", async () => {
    const objectUrl = vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:findings-test");
    const revoke = vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => undefined);
    const clickDownload = vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(() => undefined);
    render(
      <FindingsItsmExportToolbar
        runId="run-1"
        findings={[
          finding({ findingId: "f-policy", classification: "DecisionGradeFinding" }),
          finding({ findingId: "f-checklist", enforcementTier: "Advisory", classification: "ChecklistCoverage" }),
          finding({ findingId: "f-held", title: "Do not export", classification: "DecisionGradeFinding" }),
        ]}
        compact
        packageCommitted
        manifestVersionForExportGuard="00000000-0000-4000-8000-000000000001"
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: "Export 2 shown JSON. Total finding count was not stored." }));

    await waitFor(() => expect(clickDownload).toHaveBeenCalledTimes(1));
    expect(clickDownload.mock.contexts[0]).toHaveAttribute("download", "architecture-run-run-1-findings-work-items.json");
    expect(objectUrl).toHaveBeenCalledTimes(1);
    expect(revoke).toHaveBeenCalledWith("blob:findings-test");
    const [blob] = objectUrl.mock.calls[0];
    if (!(blob instanceof Blob)) {
      throw new Error("Expected the JSON download to be backed by a Blob.");
    }
    expect(blob.type).toBe("application/json;charset=utf-8");

    const text = await new Promise<string>((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result));
      reader.onerror = () => reject(reader.error);
      reader.readAsText(blob);
    });
    expect(JSON.parse(text)).toMatchObject({
      schema: "archlucid.findings-export.v1",
      runId: "run-1",
      findingCount: 1,
      omittedChecklistCoverageCount: 1,
      omittedTemporalHoldCount: 1,
      recordStatus: "Finalized review record",
      workItems: [expect.objectContaining({ findingId: "f-policy" })],
    });
  });

  it("keeps JSON download blocked when the sealed manifest version is absent", () => {
    const objectUrl = vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:findings-test");
    render(
      <FindingsItsmExportToolbar
        runId="run-1"
        findings={[finding({ findingId: "f-policy", classification: "DecisionGradeFinding" })]}
        compact
        packageCommitted
        manifestVersionForExportGuard={null}
      />,
    );

    const button = screen.getByRole("button", {
      name: "Export 1 shown JSON. Total finding count was not stored.",
    });
    expect(button).toBeDisabled();
    fireEvent.click(button);
    expect(objectUrl).not.toHaveBeenCalled();
  });
});
