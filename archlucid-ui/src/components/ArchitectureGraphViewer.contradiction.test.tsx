import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const { load, temporal } = vi.hoisted(() => ({ load: vi.fn(), temporal: vi.fn() }));
vi.mock("@/lib/load-architecture-graph-view-model", () => ({
  loadArchitectureGraphViewModel: load,
  loadArchitectureGraphViewModelAtAsOf: temporal,
}));
vi.mock("next/dynamic", () => ({ default: () => () => <div data-testid="graph-canvas" /> }));

import { ArchitectureGraphViewer } from "./ArchitectureGraphViewer";

describe("architecture graph contradiction annotation", () => {
  beforeEach(() => {
    load.mockReset();
    temporal.mockReset();
  });

  it("shows a neutral note for the authorized review, separate from graph edges", async () => {
    load.mockResolvedValue({ ok: true, graph: { nodes: [], edges: [] }, note: null });
    render(<ArchitectureGraphViewer runId="anchor" contradictionAlternatives={["false / true"]} />);
    expect(await screen.findByText("Recorded alternatives: false / true")).toBeInTheDocument();
    expect(screen.getByText("Neither exposure nor absence of exposure is established.")).toBeInTheDocument();
    expect(screen.getByTestId("graph-canvas")).toBeInTheDocument();
  });

  it("loads the exact review by default and never applies its annotation to a historical graph", async () => {
    const graph = { ok: true, graph: { nodes: [], edges: [] }, note: null };
    load.mockResolvedValue(graph);
    temporal.mockResolvedValue({ ...graph, temporalResolution: { resolvedRunId: "older" } });
    render(<ArchitectureGraphViewer runId="anchor" graphHistoryMinCreatedUtc="2026-12-01T00:00:00Z"
      anchorRunCreatedUtc="2026-12-03T00:00:00Z" contradictionAlternatives={["false / true"]} />);
    expect(await screen.findByText("Recorded alternatives: false / true")).toBeInTheDocument();
    expect(load).toHaveBeenCalledWith("anchor");
    expect(temporal).not.toHaveBeenCalled();
    fireEvent.change(screen.getByRole("slider"), { target: { value: Date.parse("2026-12-02T00:00:00Z") } });
    await waitFor(() => expect(temporal).toHaveBeenCalledWith("anchor", "2026-12-02T00:00:00.000Z"));
    expect(await screen.findByTestId("graph-canvas")).toBeInTheDocument();
    expect(screen.queryByText("Recorded alternatives: false / true")).not.toBeInTheDocument();
    fireEvent.change(screen.getByRole("slider"), { target: { value: Date.parse("2026-12-03T00:00:00Z") } });
    expect(await screen.findByText("Recorded alternatives: false / true")).toBeInTheDocument();
    expect(load).toHaveBeenCalledTimes(2);
    expect(temporal).toHaveBeenCalledTimes(1);
  });
});
