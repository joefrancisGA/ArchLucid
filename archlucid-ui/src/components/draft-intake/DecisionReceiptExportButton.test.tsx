import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DecisionReceiptExportButton } from "@/components/draft-intake/DecisionReceiptExportButton";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "archlucid" }),
}));

vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({
  useLatestSnapshotCaptureIsPartial: () => false,
}));

vi.mock("@/components/exports/SponsorExportSendHonestyStrip", () => ({
  SponsorExportSendHonestyStrip: () => <div data-testid="sponsor-export-send-honesty-strip-stub" />,
}));

describe("DecisionReceiptExportButton (committed run)", () => {
  it("mounts seal prerequisite when manifest version is missing", () => {
    render(
      <DecisionReceiptExportButton
        context={{ source: "committed-run", runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", verdict: { kind: "Feasible", summary: "Architecture is feasible for the asserted scope." } }}
        manifestVersion={null}
      />,
    );

    expect(screen.getByTestId("decision-receipt-export")).toBeDisabled();
    expect(screen.getByTestId("decision-receipt-export-blocked-reason")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-deliverables-blocked-prerequisite-decision-receipt-export")).toBeInTheDocument();
    expect(screen.getByTestId("decision-receipt-export-unsealed-not-load-failure")).toBeInTheDocument();
  });
});
