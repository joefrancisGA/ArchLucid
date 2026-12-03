import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { DecisionReceiptExportButton } from "@/components/draft-intake/DecisionReceiptExportButton";
import type { DecisionReceiptContext } from "@/lib/decision-receipt-export";

const { downloadRunReceipt, showError } = vi.hoisted(() => ({
  downloadRunReceipt: vi.fn(async () => undefined),
  showError: vi.fn(),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "archlucid" }),
}));

vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({
  useLatestSnapshotCaptureIsPartial: () => false,
}));

vi.mock("@/components/exports/SponsorExportSendHonestyStrip", () => ({
  SponsorExportSendHonestyStrip: () => <div data-testid="sponsor-export-send-honesty-strip-stub" />,
}));

vi.mock("@/lib/api/downloads-blob-trigger-decision-receipt", () => ({
  downloadRunDecisionReceiptJson: (...args: unknown[]) => downloadRunReceipt(...args),
  downloadDraftDecisionReceiptJson: vi.fn(),
}));

vi.mock("@/lib/toast", () => ({ showError }));

const runId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const context = {
  source: "committed-run",
  runId: ` ${runId} `,
  verdict: { kind: "Feasible", summary: "Architecture is feasible for the asserted scope." },
} satisfies DecisionReceiptContext;
const prerequisite = "run-detail-deliverables-blocked-prerequisite-decision-receipt-export";
const notFailedDownload = "decision-receipt-export-unsealed-not-load-failure";

function receiptButton() {
  return screen.getByRole("button", { name: "Download decision receipt (JSON)" });
}

describe("DecisionReceiptExportButton (committed run)", () => {
  beforeEach(() => {
    downloadRunReceipt.mockReset().mockResolvedValue(undefined);
    showError.mockReset();
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it.each([null, "   "])("blocks an unsealed review without attempting a download (%j)", (manifestVersion) => {
    render(<DecisionReceiptExportButton context={context} manifestVersion={manifestVersion} />);

    expect(receiptButton()).toBeDisabled();
    expect(screen.getByTestId("decision-receipt-export")).toBe(receiptButton());
    expect(screen.getByTestId("decision-receipt-export-blocked-reason")).toBeInTheDocument();
    expect(screen.getByTestId(prerequisite)).toHaveTextContent(/review is not sealed yet/i);
    expect(screen.getByTestId(notFailedDownload)).toHaveTextContent(/not a failed JSON download/i);

    fireEvent.click(receiptButton());

    expect(downloadRunReceipt).not.toHaveBeenCalled();
    expect(showError).not.toHaveBeenCalled();
  });

  it("downloads the scoped receipt after sealing and removes the stale prerequisite", async () => {
    const { rerender } = render(<DecisionReceiptExportButton context={context} manifestVersion={null} />);
    expect(receiptButton()).toBeDisabled();
    expect(downloadRunReceipt).not.toHaveBeenCalled();

    rerender(<DecisionReceiptExportButton context={context} manifestVersion="sealed-manifest-v1" />);

    expect(receiptButton()).toBeEnabled();
    expect(screen.queryByTestId("decision-receipt-export-blocked-reason")).not.toBeInTheDocument();
    expect(screen.queryByTestId(prerequisite)).not.toBeInTheDocument();
    expect(screen.queryByTestId(notFailedDownload)).not.toBeInTheDocument();
    fireEvent.click(receiptButton());

    await waitFor(() => expect(downloadRunReceipt).toHaveBeenCalledTimes(1));
    expect(downloadRunReceipt).toHaveBeenCalledWith(runId);
    expect(showError).not.toHaveBeenCalled();
  });

  it("reports an attempted sealed download failure without displaying an unsealed prerequisite", async () => {
    downloadRunReceipt.mockRejectedValueOnce(new Error("Receipt connection failed."));
    render(<DecisionReceiptExportButton context={context} manifestVersion="sealed-manifest-v1" />);

    fireEvent.click(receiptButton());

    await waitFor(() => expect(showError).toHaveBeenCalledWith("Decision receipt", "Receipt connection failed."));
    expect(downloadRunReceipt).toHaveBeenCalledTimes(1);
    expect(screen.queryByTestId(prerequisite)).not.toBeInTheDocument();
    expect(screen.queryByTestId(notFailedDownload)).not.toBeInTheDocument();
  });
});
