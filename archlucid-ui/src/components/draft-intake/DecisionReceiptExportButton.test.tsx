import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { DecisionReceiptExportButton } from "@/components/draft-intake/DecisionReceiptExportButton";
import type { DecisionReceiptContext } from "@/lib/decision-receipt-export";
import { clearOperatorScopeStorage, writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";

const { fetchReceipt, showError } = vi.hoisted(() => ({
  fetchReceipt: vi.fn<typeof fetch>(),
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

vi.mock("@/lib/api/http", () => ({
  applyCorrelationHeaders: (headers: Headers) => ({ headers, correlationId: "receipt-test-correlation" }),
  ensureOidcBearerReady: async () => undefined,
  isBrowser: () => typeof window !== "undefined",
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
    fetchReceipt.mockReset();
    showError.mockReset();
    writeOperatorScopeToStorage({
      tenantId: "receipt-test-tenant",
      workspaceId: "receipt-test-workspace",
      projectId: "receipt-test-project",
      workspaceLabel: "",
      projectLabel: "",
    });
    vi.stubGlobal("fetch", fetchReceipt);
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:decision-receipt");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(() => {});
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
    clearOperatorScopeStorage();
  });

  it.each([null, "   "])("blocks an unsealed review without attempting a download (%j)", (manifestVersion) => {
    render(<DecisionReceiptExportButton context={context} manifestVersion={manifestVersion} />);

    expect(receiptButton()).toBeDisabled();
    expect(screen.getByTestId("decision-receipt-export")).toBe(receiptButton());
    expect(screen.getByTestId("decision-receipt-export-blocked-reason")).toBeInTheDocument();
    expect(screen.getByTestId(prerequisite)).toHaveTextContent(/review is not sealed yet/i);
    expect(screen.getByTestId(notFailedDownload)).toHaveTextContent(/not a failed JSON download/i);

    fireEvent.click(receiptButton());

    expect(fetchReceipt).not.toHaveBeenCalled();
    expect(URL.createObjectURL).not.toHaveBeenCalled();
    expect(HTMLAnchorElement.prototype.click).not.toHaveBeenCalled();
    expect(showError).not.toHaveBeenCalled();
  });

  it("downloads the scoped receipt after sealing and removes the stale prerequisite", async () => {
    const payload = JSON.stringify({ schemaVersion: "archlucid.decision-receipt.v2", runId });
    fetchReceipt.mockResolvedValueOnce(new Response(payload, {
      headers: {
        "Content-Type": "application/json",
        "Content-Disposition": 'attachment; filename="sealed-receipt.json"',
      },
    }));
    const { rerender } = render(<DecisionReceiptExportButton context={context} manifestVersion={null} />);
    expect(receiptButton()).toBeDisabled();
    expect(fetchReceipt).not.toHaveBeenCalled();

    rerender(<DecisionReceiptExportButton context={context} manifestVersion="sealed-manifest-v1" />);

    expect(receiptButton()).toBeEnabled();
    expect(screen.queryByTestId("decision-receipt-export-blocked-reason")).not.toBeInTheDocument();
    expect(screen.queryByTestId(prerequisite)).not.toBeInTheDocument();
    expect(screen.queryByTestId(notFailedDownload)).not.toBeInTheDocument();
    fireEvent.click(receiptButton());

    const clickDownload = vi.mocked(HTMLAnchorElement.prototype.click);
    const createObjectURL = vi.mocked(URL.createObjectURL);
    await waitFor(() => expect(clickDownload).toHaveBeenCalledTimes(1));
    expect(createObjectURL).toHaveBeenCalledTimes(1);
    expect(fetchReceipt).toHaveBeenCalledTimes(1);
    expect(fetchReceipt).toHaveBeenCalledWith(
      `/api/proxy/v1/artifacts/runs/${runId}/decision-receipt`,
      expect.objectContaining({ method: "GET", credentials: "same-origin", cache: "no-store" }),
    );
    const headers = new Headers(fetchReceipt.mock.calls[0]?.[1]?.headers);
    expect(headers.get("Accept")).toBe("application/json");
    expect(headers.get("x-tenant-id")).toBe("receipt-test-tenant");
    expect(headers.get("x-workspace-id")).toBe("receipt-test-workspace");
    expect(headers.get("x-project-id")).toBe("receipt-test-project");
    const [blob] = createObjectURL.mock.calls[0]!;
    const download = clickDownload.mock.contexts[0] as HTMLAnchorElement;
    expect(download.download).toBe("sealed-receipt.json");
    expect(download.href).toBe("blob:decision-receipt");
    if (!("text" in blob)) throw new TypeError("Expected a downloadable Blob");
    expect(await blob.text()).toBe(payload);
    expect(showError).not.toHaveBeenCalled();
  });

  it("reports an attempted sealed download failure without displaying an unsealed prerequisite", async () => {
    fetchReceipt.mockRejectedValueOnce(new Error("Receipt connection failed."));
    render(<DecisionReceiptExportButton context={context} manifestVersion="sealed-manifest-v1" />);

    fireEvent.click(receiptButton());

    await waitFor(() => expect(showError).toHaveBeenCalledWith("Decision receipt", "Receipt connection failed."));
    expect(fetchReceipt).toHaveBeenCalledTimes(1);
    expect(URL.createObjectURL).not.toHaveBeenCalled();
    expect(HTMLAnchorElement.prototype.click).not.toHaveBeenCalled();
    expect(screen.queryByTestId(prerequisite)).not.toBeInTheDocument();
    expect(screen.queryByTestId(notFailedDownload)).not.toBeInTheDocument();
  });
});
