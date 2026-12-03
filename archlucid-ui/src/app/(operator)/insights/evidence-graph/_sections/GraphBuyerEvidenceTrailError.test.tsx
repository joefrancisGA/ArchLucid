import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GraphBuyerEvidenceTrailError } from "@/app/(operator)/insights/evidence-graph/_sections/GraphBuyerEvidenceTrailError";

describe("GraphBuyerEvidenceTrailError", () => {
  it("hides raw HTTP and request details until Technical details is expanded", () => {
    const onRetry = vi.fn();

    render(
      <GraphBuyerEvidenceTrailError
        failure={{
          message: "Request failed (404 Not Found)",
          httpStatus: 404,
          correlationId: "req-abc-123",
        }}
        runId="demo-run"
        loading={false}
        onRetry={onRetry}
        graphEndpointHint="/v1/provenance/runs/demo-run/graph"
      />,
    );

    expect(screen.getByText("Workspace data unavailable")).toBeInTheDocument();
    const retry = screen.getByRole("button", { name: "Retry" });
    expect(retry).toBeEnabled();
    fireEvent.click(retry);
    expect(onRetry).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("link", { name: "Open review" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open troubleshooting" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "System health" })).toBeInTheDocument();
    expect(screen.queryByText(/Request failed/i)).toBeNull();

    const detailsEl = screen.getByText("Technical details").closest("details");

    expect(detailsEl).not.toBeNull();
    expect(detailsEl).not.toHaveAttribute("open");
    expect(detailsEl?.textContent ?? "").toContain("404");
    expect(detailsEl?.textContent ?? "").toContain("req-abc-123");
    expect(detailsEl?.textContent ?? "").toContain("network tab");
  });

  it("uses operator-shell copy when operatorShell is true", () => {
    render(
      <GraphBuyerEvidenceTrailError
        failure={{
          message: "Request failed (404 Not Found)",
          httpStatus: 404,
        }}
        runId="demo-run"
        loading={false}
        onRetry={() => undefined}
        operatorShell
      />,
    );

    expect(screen.getByText("Graph could not be loaded")).toBeInTheDocument();
    expect(
      screen.getByText("ArchLucid could not load the evidence graph for this review."),
    ).toBeInTheDocument();
    expect(screen.queryByText("Workspace data unavailable")).toBeNull();
  });
});
