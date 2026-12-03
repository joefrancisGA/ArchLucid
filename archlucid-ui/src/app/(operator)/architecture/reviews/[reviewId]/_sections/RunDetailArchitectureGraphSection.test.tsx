import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailArchitectureGraphSection } from "./RunDetailArchitectureGraphSection";

vi.mock("@/components/ArchitectureGraphViewer", () => ({
  ArchitectureGraphViewer: () => <div data-testid="architecture-graph-viewer" />,
}));

describe("RunDetailArchitectureGraphSection", () => {
  it("does not imply a graph snapshot id exists when unavailable", () => {
    render(
      <RunDetailArchitectureGraphSection
        runId="run-1"
        buyerPolishedArtifactTable
        anchorRunCreatedUtc="2026-01-01T00:00:00Z"
        graphHistoryMinCreatedUtc="2026-01-01T00:00:00Z"
        disableTemporalBrowsing
      />,
    );

    expect(
      screen.getByText(/does not embed the architecture graph/i),
    ).toBeInTheDocument();
    expect(
      screen.getByText(/not a statement that a graph snapshot is missing/i),
    ).toBeInTheDocument();
    expect(screen.queryByText(/graph snapshot id/i)).not.toBeInTheDocument();
  });
});
